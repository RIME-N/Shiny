using Shiny.Web.Services.Carts;
using Shiny.Web.ViewModels.Favorites;

namespace Shiny.Web.Services.Favorites;

/// <summary>Favoris du client connecté. Toutes les méthodes reçoivent l'identifiant du compte, jamais une valeur du navigateur.</summary>
public interface IFavoriteService
{
    /// <summary>Ajoute le produit s'il n'est pas favori, le retire sinon (cœur de la carte et de la fiche).</summary>
    Task<FavoriteToggleResult> ToggleAsync(string userId, int productId, CancellationToken ct = default);

    Task<FavoritesViewModel> GetAsync(string userId, CancellationToken ct = default);

    /// <summary>
    /// Ajoute des favoris au panier. Un produit indisponible est refusé avec explication ;
    /// les favoris ne sont jamais supprimés par le transfert.
    /// </summary>
    Task<CartResult> TransferToCartAsync(string userId, IReadOnlyList<FavoriteTransferRequest> requests, CancellationToken ct = default);
}

public sealed record FavoriteTransferRequest(int ProductId, int VariantId, int Quantity);
