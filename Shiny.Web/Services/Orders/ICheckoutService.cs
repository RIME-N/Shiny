using Shiny.Web.ViewModels.Orders;

namespace Shiny.Web.Services.Orders;

public interface ICheckoutService
{
    /// <summary>
    /// Transforme le panier du client en commande (§ 8.4). Tout est revérifié et recalculé côté serveur,
    /// dans UNE transaction : lignes, adresse, stock, code promo et vidage du panier réussissent ensemble ou pas du tout.
    /// </summary>
    Task<CheckoutResult> PlaceOrderAsync(string userId, CheckoutFormViewModel form, CancellationToken ct = default);

    /// <summary>Résumé de la commande pour la page de confirmation. Null si elle n'existe pas ou n'appartient pas au client.</summary>
    Task<OrderConfirmationViewModel?> GetConfirmationAsync(string userId, string orderNumber, CancellationToken ct = default);
}
