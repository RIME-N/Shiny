using System.Globalization;
using Shiny.Web.Models;
using Shiny.Web.Models.Entities;
using Shiny.Web.Services.Promo;

namespace Shiny.Web.Services.Pricing;

public enum DiscountStatus
{
    Active,
    Scheduled,
    Expired,
    Inactive
}

/// <summary>
/// Règles des soldes, sans accès à la base : faciles à tester (partie 10).
/// Un prix réduit n'est jamais négatif (règle 19) et il est arrondi au millime.
/// </summary>
public static class PriceRules
{
    /// <summary>Pourcentage maximal accepté : un produit n'est jamais donné.</summary>
    public const decimal MaxPercentage = 90m;

    /// <summary>Jour courant en Tunisie (les dates de soldes sont des jours tunisiens, comme les codes promo).</summary>
    public static DateOnly Today(DateTimeOffset utcNow) => PromoRules.Today(utcNow);

    public static decimal Round(decimal value) => decimal.Round(value, 3, MidpointRounding.AwayFromZero);

    /// <summary>Prix après réduction : 50 DT avec -20 % donne 40 DT ; jamais moins de 0.</summary>
    public static decimal ApplyDiscount(decimal regularPrice, PromoDiscountType type, decimal value)
    {
        var price = Round(regularPrice);
        if (price <= 0m || value <= 0m)
        {
            return price;
        }

        var reduced = type == PromoDiscountType.Percentage
            ? price - price * Math.Min(value, 100m) / 100m
            : price - value;

        return Round(Math.Max(0m, reduced));
    }

    /// <summary>Pourcentage économisé, arrondi à l'unité (affiché « -20 % »).</summary>
    public static int PercentOff(decimal regularPrice, decimal appliedPrice)
        => regularPrice <= 0m || appliedPrice >= regularPrice
            ? 0
            : (int)Math.Round((regularPrice - appliedPrice) / regularPrice * 100m, MidpointRounding.AwayFromZero);

    public static bool IsRunningOn(ProductDiscount d, DateOnly today)
        => d.IsActive && d.StartDate <= today && today <= d.EndDate;

    /// <summary>Deux périodes [début, fin] se chevauchent-elles ? (bornes incluses)</summary>
    public static bool Overlaps(DateOnly start1, DateOnly end1, DateOnly start2, DateOnly end2)
        => start1 <= end2 && start2 <= end1;

    public static DiscountStatus StatusOf(ProductDiscount d, DateOnly today)
    {
        if (!d.IsActive) return DiscountStatus.Inactive;
        if (today > d.EndDate) return DiscountStatus.Expired;
        if (today < d.StartDate) return DiscountStatus.Scheduled;
        return DiscountStatus.Active;
    }

    public static string StatusLabel(DiscountStatus status) => status switch
    {
        DiscountStatus.Active => "En cours",
        DiscountStatus.Scheduled => "Programmée",
        DiscountStatus.Expired => "Terminée",
        DiscountStatus.Inactive => "Désactivée",
        _ => string.Empty
    };

    public static string DescribeValue(PromoDiscountType type, decimal value)
        => type == PromoDiscountType.Percentage
            ? $"-{value.ToString("0.##", CultureInfo.InvariantCulture)} %"
            : $"-{Money.Format(value)}";
}

/// <summary>Solde en cours pour un produit, prête à être appliquée à n'importe lequel de ses prix.</summary>
public sealed record ActiveDiscount(
    int Id,
    int ProductId,
    PromoDiscountType Type,
    decimal Value,
    DateOnly EndDate,
    string? Label)
{
    public decimal Apply(decimal regularPrice) => PriceRules.ApplyDiscount(regularPrice, Type, Value);
}
