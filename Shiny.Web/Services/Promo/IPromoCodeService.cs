namespace Shiny.Web.Services.Promo;

/// <summary>Codes promo côté client : appliquer, retirer, revérifier. Le navigateur n'envoie que le texte du code.</summary>
public interface IPromoCodeService
{
    /// <summary>Code appliqué au panier, revérifié maintenant (dates, limites, minimum). Null si aucun code.</summary>
    Task<AppliedPromo?> GetAppliedAsync(string userId, decimal subtotal, decimal productDiscount, decimal? nonDiscounted = null, CancellationToken ct = default);

    /// <summary>Vérifie puis applique le code (il remplace un éventuel code déjà appliqué). Refusé : rien n'est enregistré.</summary>
    Task<PromoEvaluation> ApplyAsync(string userId, string? code, decimal subtotal, decimal productDiscount, decimal? nonDiscounted = null, CancellationToken ct = default);

    Task RemoveAsync(string userId, CancellationToken ct = default);

    /// <summary>
    /// À appeler par la création de commande (partie 6), dans sa transaction et AVANT de vider le panier :
    /// incrémente le compteur sans jamais dépasser la limite globale, et enregistre l'utilisation du client.
    /// Retourne false si le code est épuisé (la commande doit alors être refusée ou recalculée).
    /// </summary>
    Task<bool> RecordUsageAsync(string userId, int promoCodeId, int? orderId, decimal discountAmount, CancellationToken ct = default);
}
