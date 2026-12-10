using Shiny.Web.Models;
using Shiny.Web.Models.Entities;

namespace Shiny.Web.Services.Promo;

public enum PromoRefusal
{
    None,
    NotFound,
    EmptyCart,
    Inactive,
    NotStarted,
    Expired,
    BelowMinimum,
    GlobalLimitReached,
    UserLimitReached,
    CannotCombine
}

/// <summary>Résultat de la vérification d'un code : valide (avec la réduction) ou refusé (avec la raison).</summary>
public sealed record PromoEvaluation(bool IsValid, PromoRefusal Refusal, string Message, decimal Discount)
{
    public static PromoEvaluation Valid(decimal discount, string message) => new(true, PromoRefusal.None, message, discount);
    public static PromoEvaluation Refused(PromoRefusal refusal, string message) => new(false, refusal, message, 0m);
}

public enum PromoStatus
{
    Active,
    Inactive,
    Scheduled,
    Expired,
    Exhausted
}

/// <summary>
/// Toutes les règles des codes promo au même endroit, sans accès à la base : faciles à tester (partie 10).
/// Ordre des contrôles = celui du cahier des charges (§ 7.3) : existe, actif, période, minimum, limites, cumul.
/// </summary>
public static class PromoRules
{
    /// <summary>La Tunisie est à UTC+1 toute l'année : les dates des codes sont des jours tunisiens.</summary>
    public static readonly TimeSpan TunisiaOffset = TimeSpan.FromHours(1);

    public static DateOnly Today(DateTimeOffset utcNow)
        => DateOnly.FromDateTime(utcNow.ToOffset(TunisiaOffset).DateTime);

    /// <summary>Espaces retirés, majuscules : « bienvenue10 » et « BIENVENUE10 » sont le même code.</summary>
    public static string Normalize(string? code)
        => (code ?? string.Empty).Trim().ToUpperInvariant();

    public static decimal ComputeDiscount(PromoDiscountType type, decimal value, decimal baseAmount)
    {
        if (baseAmount <= 0m || value <= 0m)
        {
            return 0m;
        }

        var raw = type == PromoDiscountType.Percentage
            ? baseAmount * Math.Min(value, 100m) / 100m
            : value;

        // Jamais plus que le montant des articles : le total ne devient pas négatif (règle 19).
        return decimal.Round(Math.Min(raw, baseAmount), 3, MidpointRounding.AwayFromZero);
    }

    /// <param name="subtotal">Montant des articles achetables, avant réductions.</param>
    /// <param name="productDiscount">Réductions de soldes déjà appliquées aux produits (0 tant que la partie 5 n'existe pas).</param>
    /// <param name="userUsageCount">Nombre de fois que ce client a déjà utilisé le code.</param>
    /// <param name="nonDiscountedAmount">
    /// Partie 5 : montant des articles SANS solde. Règle de l'équipe : pas de cumul sur un même article.
    /// Un code non cumulable ne réduit donc que ces articles-là ; s'il n'y en a aucun, il est refusé.
    /// Null : toutes les lignes comptent (ancien comportement).
    /// </param>
    public static PromoEvaluation Evaluate(
        PromoCode? code, DateOnly today, decimal subtotal, decimal productDiscount, int userUsageCount,
        decimal? nonDiscountedAmount = null)
    {
        if (code is null)
        {
            return PromoEvaluation.Refused(PromoRefusal.NotFound, "Ce code promo n'existe pas.");
        }

        if (subtotal <= 0m)
        {
            return PromoEvaluation.Refused(PromoRefusal.EmptyCart, "Ajoutez des articles disponibles à votre panier pour utiliser un code.");
        }

        if (!code.IsActive)
        {
            return PromoEvaluation.Refused(PromoRefusal.Inactive, "Ce code promo n'est plus actif.");
        }

        if (today < code.StartDate)
        {
            return PromoEvaluation.Refused(PromoRefusal.NotStarted,
                $"Ce code sera valable à partir du {code.StartDate:dd/MM/yyyy}.");
        }

        if (today > code.EndDate)
        {
            return PromoEvaluation.Refused(PromoRefusal.Expired,
                $"Ce code a expiré le {code.EndDate:dd/MM/yyyy}.");
        }

        var baseAmount = Math.Max(0m, subtotal - productDiscount);

        // Code non cumulable : seuls les articles non soldés peuvent être réduits.
        var combinable = code.CanCombineWithProductDiscounts;
        var discountBase = combinable || nonDiscountedAmount is null ? baseAmount : Math.Max(0m, nonDiscountedAmount.Value);

        if (code.MinimumOrderAmount is decimal minimum && baseAmount < minimum)
        {
            return PromoEvaluation.Refused(PromoRefusal.BelowMinimum,
                $"Ce code demande un montant minimum de {Money.Format(minimum)} (il vous manque {Money.Format(minimum - baseAmount)}).");
        }

        if (code.GlobalUsageLimit is int global && code.UsageCount >= global)
        {
            return PromoEvaluation.Refused(PromoRefusal.GlobalLimitReached, "Ce code a atteint son nombre maximal d'utilisations.");
        }

        if (code.PerUserUsageLimit is int perUser && userUsageCount >= perUser)
        {
            return PromoEvaluation.Refused(PromoRefusal.UserLimitReached,
                perUser == 1 ? "Vous avez déjà utilisé ce code." : $"Vous avez déjà utilisé ce code {userUsageCount} fois (maximum {perUser}).");
        }

        if (productDiscount > 0m && !combinable && discountBase <= 0m)
        {
            return PromoEvaluation.Refused(PromoRefusal.CannotCombine,
                "Ce code n'est pas cumulable avec les produits soldés de votre panier.");
        }

        var discount = ComputeDiscount(code.DiscountType, code.DiscountValue, discountBase);
        return PromoEvaluation.Valid(discount, $"Code {code.Code} appliqué : -{Money.Format(discount)}.");
    }

    /// <summary>État affiché dans la liste d'administration.</summary>
    public static PromoStatus StatusOf(PromoCode code, DateOnly today)
    {
        if (!code.IsActive) return PromoStatus.Inactive;
        if (today > code.EndDate) return PromoStatus.Expired;
        if (code.GlobalUsageLimit is int limit && code.UsageCount >= limit) return PromoStatus.Exhausted;
        if (today < code.StartDate) return PromoStatus.Scheduled;
        return PromoStatus.Active;
    }

    public static string StatusLabel(PromoStatus status) => status switch
    {
        PromoStatus.Active => "Actif",
        PromoStatus.Inactive => "Désactivé",
        PromoStatus.Scheduled => "Programmé",
        PromoStatus.Expired => "Expiré",
        PromoStatus.Exhausted => "Épuisé",
        _ => string.Empty
    };

    public static string DescribeValue(PromoCode code)
        => code.DiscountType == PromoDiscountType.Percentage
            ? $"-{code.DiscountValue.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)} %"
            : $"-{Money.Format(code.DiscountValue)}";
}
