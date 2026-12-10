using Microsoft.EntityFrameworkCore;
using Shiny.Web.Data;
using Shiny.Web.Models.Entities;

namespace Shiny.Web.Services.Pricing;

public class PriceService(ApplicationDbContext db, TimeProvider timeProvider) : IPriceService
{
    private static readonly IReadOnlyDictionary<int, ActiveDiscount> Empty = new Dictionary<int, ActiveDiscount>();

    public DateOnly Today => PriceRules.Today(timeProvider.GetUtcNow());

    public async Task<IReadOnlyDictionary<int, ActiveDiscount>> GetActiveDiscountsAsync(
        IEnumerable<int> productIds, CancellationToken ct = default)
    {
        var ids = productIds.Where(id => id > 0).Distinct().ToList();
        if (ids.Count == 0)
        {
            return Empty;
        }

        var today = Today;
        var rows = await db.Set<ProductDiscount>()
            .AsNoTracking()
            .Where(d => ids.Contains(d.ProductId) && d.IsActive && d.StartDate <= today && d.EndDate >= today)
            .OrderByDescending(d => d.Id)
            .Select(d => new ActiveDiscount(d.Id, d.ProductId, d.DiscountType, d.DiscountValue, d.EndDate, d.Label))
            .ToListAsync(ct);

        // L'administration interdit les chevauchements ; par sécurité, la solde la plus récente l'emporte.
        return rows
            .GroupBy(d => d.ProductId)
            .ToDictionary(g => g.Key, g => g.First());
    }
}
