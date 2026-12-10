using Microsoft.EntityFrameworkCore;
using Shiny.Web.Data;
using Shiny.Web.Models.Entities;
using Shiny.Web.Services.Catalog;
using Shiny.Web.Services.Pricing;

namespace Shiny.Web.Services.Recommendations;

public class RecommendationService(ApplicationDbContext db, TimeProvider timeProvider) : IRecommendationService
{
    public async Task<Suggestions> GetForUserAsync(string userId, int count, CancellationToken ct = default)
    {
        count = Math.Clamp(count, 1, 12);
        var today = PriceRules.Today(timeProvider.GetUtcNow());
        var sales = CatalogQuery.DeliveredItems(db.Set<OrderItem>().AsNoTracking());

        // Achats du client : commandes non annulées (l'intention d'achat compte, même avant la livraison).
        var bought = db.Set<OrderItem>().AsNoTracking()
            .Where(i => i.Order!.UserId == userId && i.Order!.Status != OrderStatus.Cancelled);

        var purchasedIds = await bought.Select(i => i.ProductId).Distinct().ToListAsync(ct);
        var categoryIds = await bought
            .GroupBy(i => i.Product!.CategoryId)
            .OrderByDescending(g => g.Sum(i => i.Quantity))
            .Select(g => g.Key)
            .ToListAsync(ct);

        IQueryable<Product> Base() => CatalogQuery.Apply(db.Products.AsNoTracking(),
                new CatalogFilter { Sort = CatalogSort.Popular, InStockOnly = true, Today = today }, sales)
            .Include(p => p.Category)
            .Include(p => p.Variants);

        var picked = new List<Product>();
        var basis = SuggestionBasis.Newest;

        if (categoryIds.Count > 0)
        {
            picked.AddRange(await Base()
                .Where(p => categoryIds.Contains(p.CategoryId) && !purchasedIds.Contains(p.Id))
                .Take(count)
                .ToListAsync(ct));

            if (picked.Count > 0)
            {
                basis = SuggestionBasis.PurchaseHistory;
            }
        }

        if (picked.Count < count)
        {
            var excluded = purchasedIds.Concat(picked.Select(p => p.Id)).ToList();
            var missing = count - picked.Count;

            var popular = await Base()
                .Where(p => !excluded.Contains(p.Id) && sales.Any(s => s.ProductId == p.Id))
                .Take(missing)
                .ToListAsync(ct);

            picked.AddRange(popular);
            if (popular.Count > 0)
            {
                basis = basis == SuggestionBasis.PurchaseHistory ? SuggestionBasis.PurchaseHistoryAndPopular : SuggestionBasis.Popular;
            }
        }

        if (picked.Count < count)
        {
            var excluded = purchasedIds.Concat(picked.Select(p => p.Id)).ToList();
            var newest = await CatalogQuery.Apply(db.Products.AsNoTracking(),
                    new CatalogFilter { Sort = CatalogSort.Newest, InStockOnly = true, Today = today })
                .Where(p => !excluded.Contains(p.Id))
                .Include(p => p.Category)
                .Include(p => p.Variants)
                .Take(count - picked.Count)
                .ToListAsync(ct);

            // Les nouveautés complètent la liste sans changer l'étiquette si elle repose déjà sur autre chose.
            if (picked.Count == 0 && newest.Count > 0)
            {
                basis = SuggestionBasis.Newest;
            }

            picked.AddRange(newest);
        }

        return new Suggestions(picked, basis);
    }
}
