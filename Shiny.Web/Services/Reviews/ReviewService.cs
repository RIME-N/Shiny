using Microsoft.EntityFrameworkCore;
using Shiny.Web.Data;
using Shiny.Web.Models.Entities;
using Shiny.Web.ViewModels.Reviews;

namespace Shiny.Web.Services.Reviews;

public class ReviewService(ApplicationDbContext db) : IReviewService
{
    private const int PageSize = 8;
    private const int AdminPageSize = 15;

    public async Task<IReadOnlyDictionary<int, RatingSummary>> GetSummariesAsync(IEnumerable<int> productIds, CancellationToken ct = default)
    {
        var ids = productIds.Distinct().ToList();
        if (ids.Count == 0)
        {
            return new Dictionary<int, RatingSummary>();
        }

        var rows = await db.Set<Review>().AsNoTracking()
            .Where(r => r.IsVisible && ids.Contains(r.ProductId))
            .GroupBy(r => r.ProductId)
            .Select(g => new { ProductId = g.Key, Average = g.Average(r => (double)r.Rating), Count = g.Count() })
            .ToListAsync(ct);

        return rows.ToDictionary(r => r.ProductId, r => new RatingSummary(ReviewRules.RoundAverage(r.Average), r.Count));
    }

    public async Task<ProductReviewsViewModel> GetForProductAsync(int productId, string? userId, int page, CancellationToken ct = default)
    {
        var visible = db.Set<Review>().AsNoTracking().Where(r => r.ProductId == productId && r.IsVisible);
        var total = await visible.CountAsync(ct);
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);

        var rows = await visible
            .OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id)
            .Skip((page - 1) * PageSize).Take(PageSize)
            .Select(r => new { r.Id, r.Rating, r.Comment, r.CreatedAt, r.UserId, r.User!.FirstName, r.User!.LastName })
            .ToListAsync(ct);

        var summaries = await GetSummariesAsync([productId], ct);

        var model = new ProductReviewsViewModel
        {
            ProductId = productId,
            Summary = summaries.GetValueOrDefault(productId) ?? new RatingSummary(0, 0),
            Page = page,
            TotalPages = totalPages,
            IsAuthenticated = userId is not null,
            Form = new ReviewFormViewModel { ProductId = productId },
            Items = rows.Select(r => new ReviewItemViewModel
            {
                Id = r.Id,
                Rating = r.Rating,
                Comment = r.Comment,
                CreatedAt = r.CreatedAt,
                Author = ReviewRules.DisplayName(r.FirstName, r.LastName),
                IsMine = r.UserId == userId
            }).ToList()
        };

        if (userId is not null)
        {
            model.CanReview = await IsEligibleAsync(userId, productId, ct);

            var own = await db.Set<Review>().AsNoTracking()
                .Where(r => r.ProductId == productId && r.UserId == userId)
                .Select(r => new { r.Rating, r.Comment, r.IsVisible })
                .FirstOrDefaultAsync(ct);

            if (own is not null)
            {
                model.HasOwnReview = true;
                model.OwnReviewHidden = !own.IsVisible;
                model.Form.Rating = own.Rating;
                model.Form.Comment = own.Comment;
            }
        }

        return model;
    }

    public async Task<ReviewSaveResult> SaveAsync(string userId, int productId, int rating, string? comment, CancellationToken ct = default)
    {
        if (!ReviewRules.IsValidRating(rating))
        {
            return ReviewSaveResult.InvalidRating;
        }

        if (!await db.Products.AnyAsync(p => p.Id == productId && p.IsActive, ct))
        {
            return ReviewSaveResult.ProductNotFound;
        }

        // La règle est vérifiée ici, côté serveur : le formulaire caché n'est pas une protection.
        if (!await IsEligibleAsync(userId, productId, ct))
        {
            return ReviewSaveResult.NotEligible;
        }

        var text = ReviewRules.NormalizeComment(comment);
        var existing = await db.Set<Review>().FirstOrDefaultAsync(r => r.ProductId == productId && r.UserId == userId, ct);

        if (existing is not null)
        {
            existing.Rating = rating;
            existing.Comment = text;
            existing.UpdatedAt = DateTime.UtcNow;
            await db.SaveChangesAsync(ct);
            return ReviewSaveResult.Updated;
        }

        db.Set<Review>().Add(new Review { ProductId = productId, UserId = userId, Rating = rating, Comment = text });
        try
        {
            await db.SaveChangesAsync(ct);
            return ReviewSaveResult.Created;
        }
        catch (DbUpdateException)
        {
            // Double envoi simultané : l'index unique a empêché le doublon, l'autre requête a créé l'avis.
            db.ChangeTracker.Clear();
            return ReviewSaveResult.Updated;
        }
    }

    public async Task<AdminReviewListViewModel> ListForAdminAsync(string? query, int? rating, string? state, int page, CancellationToken ct = default)
    {
        var reviews = db.Set<Review>().AsNoTracking().AsQueryable();

        var text = (query ?? string.Empty).Trim();
        if (text.Length > 0)
        {
            reviews = reviews.Where(r =>
                r.Product!.Name.Contains(text) || (r.Comment != null && r.Comment.Contains(text)) ||
                r.User!.FirstName.Contains(text) || r.User!.LastName.Contains(text) || r.User!.Email!.Contains(text));
        }

        if (rating is >= 1 and <= 5)
        {
            reviews = reviews.Where(r => r.Rating == rating);
        }

        reviews = state switch
        {
            "visible" => reviews.Where(r => r.IsVisible),
            "hidden" => reviews.Where(r => !r.IsVisible),
            _ => reviews
        };

        var total = await reviews.CountAsync(ct);
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)AdminPageSize));
        page = Math.Clamp(page, 1, totalPages);

        var items = await reviews
            .OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id)
            .Skip((page - 1) * AdminPageSize).Take(AdminPageSize)
            .Select(r => new AdminReviewRowViewModel
            {
                Id = r.Id,
                ProductId = r.ProductId,
                ProductName = r.Product!.Name,
                Author = r.User!.FirstName + " " + r.User!.LastName,
                Email = r.User!.Email,
                Rating = r.Rating,
                Comment = r.Comment,
                IsVisible = r.IsVisible,
                CreatedAt = r.CreatedAt
            })
            .ToListAsync(ct);

        return new AdminReviewListViewModel
        {
            Items = items, Page = page, TotalPages = totalPages, TotalCount = total,
            Query = text.Length > 0 ? text : null, Rating = rating, State = state
        };
    }

    public async Task<bool> SetVisibleAsync(int reviewId, bool visible, CancellationToken ct = default)
        => await db.Set<Review>().Where(r => r.Id == reviewId)
               .ExecuteUpdateAsync(s => s.SetProperty(r => r.IsVisible, visible), ct) > 0;

    /// <summary>Une commande LIVRÉE du client contient le produit (§ 10).</summary>
    private Task<bool> IsEligibleAsync(string userId, int productId, CancellationToken ct)
        => db.Set<OrderItem>().AnyAsync(i =>
            i.ProductId == productId && i.Order!.UserId == userId && i.Order!.Status == OrderStatus.Delivered, ct);
}
