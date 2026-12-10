using Microsoft.EntityFrameworkCore;
using Shiny.Web.Data;
using Shiny.Web.Models.Entities;
using Shiny.Web.ViewModels.Pricing;

namespace Shiny.Web.Services.Pricing;

public class DiscountAdminService(ApplicationDbContext db, TimeProvider timeProvider) : IDiscountAdminService
{
    private const int PageSize = 15;

    public async Task<DiscountListViewModel> ListAsync(string? query, string? state, int page, CancellationToken ct = default)
    {
        var today = PriceRules.Today(timeProvider.GetUtcNow());
        var discounts = db.Set<ProductDiscount>().AsNoTracking().AsQueryable();

        var q = query?.Trim();
        if (!string.IsNullOrEmpty(q))
        {
            discounts = discounts.Where(d => d.Product!.Name.Contains(q) || (d.Label != null && d.Label.Contains(q)));
        }

        // Mêmes définitions que PriceRules.StatusOf, exprimées en SQL.
        discounts = state switch
        {
            "active" => discounts.Where(d => d.IsActive && d.StartDate <= today && d.EndDate >= today),
            "scheduled" => discounts.Where(d => d.IsActive && d.StartDate > today),
            "expired" => discounts.Where(d => d.IsActive && d.EndDate < today),
            "inactive" => discounts.Where(d => !d.IsActive),
            _ => discounts
        };

        var total = await discounts.CountAsync(ct);
        var pages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        var current = Math.Clamp(page, 1, pages);

        var rows = await discounts
            .OrderByDescending(d => d.StartDate).ThenByDescending(d => d.Id)
            .Skip((current - 1) * PageSize).Take(PageSize)
            .Select(d => new
            {
                d.Id, d.ProductId, ProductName = d.Product!.Name, d.Product!.BasePrice,
                d.Label, d.DiscountType, d.DiscountValue, d.StartDate, d.EndDate, d.IsActive
            })
            .ToListAsync(ct);

        return new DiscountListViewModel
        {
            Query = query,
            State = state,
            Page = current,
            TotalPages = pages,
            TotalCount = total,
            Items = rows.Select(r =>
            {
                var entity = new ProductDiscount { IsActive = r.IsActive, StartDate = r.StartDate, EndDate = r.EndDate };
                return new DiscountRowViewModel
                {
                    Id = r.Id,
                    ProductId = r.ProductId,
                    ProductName = r.ProductName,
                    ProductPrice = r.BasePrice,
                    Label = r.Label,
                    ValueLabel = PriceRules.DescribeValue(r.DiscountType, r.DiscountValue),
                    SalePrice = PriceRules.ApplyDiscount(r.BasePrice, r.DiscountType, r.DiscountValue),
                    StartDate = r.StartDate,
                    EndDate = r.EndDate,
                    IsActive = r.IsActive,
                    Status = PriceRules.StatusOf(entity, today)
                };
            }).ToList()
        };
    }

    public Task<ProductDiscount?> GetAsync(int id, CancellationToken ct = default)
        => db.Set<ProductDiscount>().AsNoTracking().FirstOrDefaultAsync(d => d.Id == id, ct);

    public async Task<IReadOnlyList<DiscountProductOption>> ProductOptionsAsync(CancellationToken ct = default)
        => await db.Products.AsNoTracking()
            .Where(p => p.IsActive)
            .OrderBy(p => p.Name)
            .Select(p => new DiscountProductOption(p.Id, p.Name, p.BasePrice))
            .ToListAsync(ct);

    public async Task<DiscountSaveResult> SaveAsync(int id, DiscountFormViewModel form, CancellationToken ct = default)
    {
        var basePrice = await db.Products.AsNoTracking()
            .Where(p => p.Id == form.ProductId)
            .Select(p => (decimal?)p.BasePrice)
            .FirstOrDefaultAsync(ct);
        if (basePrice is null)
        {
            return DiscountSaveResult.ProductNotFound;
        }

        // Le prix soldé doit rester strictement positif (règle 19) : un produit n'est jamais gratuit.
        if (PriceRules.ApplyDiscount(basePrice.Value, form.DiscountType, form.ParsedValue) <= 0m)
        {
            return DiscountSaveResult.PriceTooLow;
        }

        var start = form.StartDate!.Value;
        var end = form.EndDate!.Value;

        // Une seule solde à la fois par produit : pas de chevauchement avec une autre solde active.
        if (form.IsActive)
        {
            var others = await db.Set<ProductDiscount>().AsNoTracking()
                .Where(d => d.ProductId == form.ProductId && d.IsActive && d.Id != id)
                .Select(d => new { d.StartDate, d.EndDate })
                .ToListAsync(ct);
            if (others.Any(o => PriceRules.Overlaps(start, end, o.StartDate, o.EndDate)))
            {
                return DiscountSaveResult.Overlap;
            }
        }

        ProductDiscount entity;
        if (id == 0)
        {
            entity = new ProductDiscount { CreatedAt = DateTime.UtcNow };
            db.Set<ProductDiscount>().Add(entity);
        }
        else
        {
            var existing = await db.Set<ProductDiscount>().FirstOrDefaultAsync(d => d.Id == id, ct);
            if (existing is null)
            {
                return DiscountSaveResult.NotFound;
            }

            entity = existing;
            entity.UpdatedAt = DateTime.UtcNow;
        }

        form.ApplyTo(entity);
        await db.SaveChangesAsync(ct);
        return DiscountSaveResult.Saved;
    }

    public async Task<bool> SetActiveAsync(int id, bool isActive, CancellationToken ct = default)
    {
        var entity = await db.Set<ProductDiscount>().FirstOrDefaultAsync(d => d.Id == id, ct);
        if (entity is null)
        {
            return false;
        }

        entity.IsActive = isActive;
        entity.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct = default)
    {
        // Les commandes gardent leurs prix figés : supprimer une solde ne change pas l'historique.
        var deleted = await db.Set<ProductDiscount>().Where(d => d.Id == id).ExecuteDeleteAsync(ct);
        return deleted > 0;
    }
}
