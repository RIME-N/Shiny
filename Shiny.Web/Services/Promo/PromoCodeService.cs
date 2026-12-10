using Microsoft.EntityFrameworkCore;
using Shiny.Web.Data;
using Shiny.Web.Models.Entities;

namespace Shiny.Web.Services.Promo;

public class PromoCodeService(ApplicationDbContext db, TimeProvider timeProvider) : IPromoCodeService
{
    private DateOnly Today => PromoRules.Today(timeProvider.GetUtcNow());

    public async Task<AppliedPromo?> GetAppliedAsync(
        string userId, decimal subtotal, decimal productDiscount, decimal? nonDiscounted = null, CancellationToken ct = default)
    {
        var applied = await db.Set<CartPromo>()
            .AsNoTracking()
            .Where(c => c.UserId == userId)
            .Select(c => c.PromoCode!)
            .FirstOrDefaultAsync(ct);

        if (applied is null)
        {
            return null;
        }

        var evaluation = PromoRules.Evaluate(
            applied, Today, subtotal, productDiscount, await UserUsageAsync(userId, applied.Id, ct), nonDiscounted);

        return new AppliedPromo(applied.Id, applied.Code, applied.Description,
            applied.DiscountType, applied.DiscountValue, evaluation);
    }

    public async Task<PromoEvaluation> ApplyAsync(
        string userId, string? code, decimal subtotal, decimal productDiscount, decimal? nonDiscounted = null, CancellationToken ct = default)
    {
        var normalized = PromoRules.Normalize(code);
        if (normalized.Length == 0)
        {
            return PromoEvaluation.Refused(PromoRefusal.NotFound, "Saisissez un code promo.");
        }

        var promo = await db.Set<PromoCode>().AsNoTracking().FirstOrDefaultAsync(p => p.Code == normalized, ct);
        var evaluation = PromoRules.Evaluate(
            promo, Today, subtotal, productDiscount, promo is null ? 0 : await UserUsageAsync(userId, promo.Id, ct), nonDiscounted);

        if (!evaluation.IsValid || promo is null)
        {
            return evaluation;
        }

        var existing = await db.Set<CartPromo>().FirstOrDefaultAsync(c => c.UserId == userId, ct);
        if (existing is null)
        {
            db.Set<CartPromo>().Add(new CartPromo { UserId = userId, PromoCodeId = promo.Id, AppliedAt = DateTime.UtcNow });
        }
        else
        {
            existing.PromoCodeId = promo.Id;
            existing.AppliedAt = DateTime.UtcNow;
        }

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Double clic : l'autre requête a déjà enregistré le code.
            db.ChangeTracker.Clear();
        }

        return evaluation;
    }

    public async Task RemoveAsync(string userId, CancellationToken ct = default)
        => await db.Set<CartPromo>().Where(c => c.UserId == userId).ExecuteDeleteAsync(ct);

    public async Task<bool> RecordUsageAsync(
        string userId, int promoCodeId, int? orderId, decimal discountAmount, CancellationToken ct = default)
    {
        // Une seule instruction SQL : « UsageCount + 1 seulement si la limite n'est pas atteinte ».
        // Deux commandes simultanées ne peuvent donc pas dépasser la limite globale (règle 20).
        var updated = await db.Set<PromoCode>()
            .Where(p => p.Id == promoCodeId && (p.GlobalUsageLimit == null || p.UsageCount < p.GlobalUsageLimit))
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.UsageCount, p => p.UsageCount + 1), ct);

        if (updated == 0)
        {
            return false;
        }

        db.Set<PromoCodeUsage>().Add(new PromoCodeUsage
        {
            PromoCodeId = promoCodeId,
            UserId = userId,
            OrderId = orderId,
            DiscountAmount = decimal.Round(discountAmount, 3, MidpointRounding.AwayFromZero),
            UsedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync(ct);
        return true;
    }

    private Task<int> UserUsageAsync(string userId, int promoCodeId, CancellationToken ct)
        => db.Set<PromoCodeUsage>().CountAsync(u => u.PromoCodeId == promoCodeId && u.UserId == userId, ct);
}
