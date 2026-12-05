using Shiny.Web.Models.Entities;

namespace Shiny.Web.Services.Promo;

/// <summary>Code actuellement appliqué au panier d'un client, avec le résultat de sa revérification.</summary>
public sealed record AppliedPromo(
    int PromoCodeId,
    string Code,
    string? Description,
    PromoDiscountType DiscountType,
    decimal DiscountValue,
    PromoEvaluation Evaluation);
