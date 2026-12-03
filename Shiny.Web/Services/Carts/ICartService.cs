using Shiny.Web.ViewModels.Carts;

namespace Shiny.Web.Services.Carts;

/// <summary>
/// Panier du client connecté. Toutes les méthodes reçoivent l'identifiant de l'utilisateur
/// (<c>userManager.GetUserId(User)</c>), jamais une valeur venue du navigateur.
/// Utilisé aussi par les favoris (partie 4, lot B) et par la commande (partie 6).
/// </summary>
public interface ICartService
{
    /// <summary>Panier complet, prix et disponibilités recalculés depuis la base.</summary>
    Task<CartViewModel> GetCartAsync(string userId, CancellationToken ct = default);

    /// <summary>Nombre total d'articles (somme des quantités), pour le badge du menu.</summary>
    Task<int> GetItemCountAsync(string userId, CancellationToken ct = default);

    /// <summary>
    /// Ajoute une variante. Si elle est déjà dans le panier, la quantité s'additionne.
    /// Refusé si la variante, le produit ou la catégorie est inactif, ou en rupture ;
    /// quantité limitée (avec message) si le stock ne suffit pas.
    /// </summary>
    Task<CartResult> AddAsync(string userId, int variantId, int quantity, CancellationToken ct = default);

    /// <summary>Change la quantité d'une ligne. 0 retire la ligne.</summary>
    Task<CartResult> UpdateQuantityAsync(string userId, int cartItemId, int quantity, CancellationToken ct = default);

    /// <summary>Retire une ligne.</summary>
    Task<CartResult> RemoveAsync(string userId, int cartItemId, CancellationToken ct = default);

    /// <summary>Vide le panier (après la création d'une commande, partie 6).</summary>
    Task ClearAsync(string userId, CancellationToken ct = default);
}
