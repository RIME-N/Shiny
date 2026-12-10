namespace Shiny.Web.Services.Pricing;

/// <summary>
/// Prix réellement appliqués (soldes comprises), calculés côté serveur à chaque demande :
/// une solde expirée ne s'applique plus, même si une page est restée ouverte (§ 7.1).
/// Utilisé par le catalogue, le panier, les favoris et la commande (partie 6).
/// </summary>
public interface IPriceService
{
    /// <summary>Jour courant en Tunisie.</summary>
    DateOnly Today { get; }

    /// <summary>Solde en cours pour chacun des produits donnés (les produits sans solde sont absents du résultat).</summary>
    Task<IReadOnlyDictionary<int, ActiveDiscount>> GetActiveDiscountsAsync(
        IEnumerable<int> productIds, CancellationToken ct = default);
}
