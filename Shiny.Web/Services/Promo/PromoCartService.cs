using Shiny.Web.Services.Carts;
using Shiny.Web.ViewModels.Carts;

namespace Shiny.Web.Services.Promo;

/// <summary>
/// Enveloppe le panier de la partie 4 (lot A) : le code promo appliqué est revérifié à chaque affichage
/// (dates, minimum, limites, cumul) puis sa réduction est ajoutée au total, côté serveur.
/// Les autres opérations sont transmises telles quelles.
/// </summary>
public class PromoCartService(CartService inner, IPromoCodeService promo) : ICartService
{
    public async Task<CartViewModel> GetCartAsync(string userId, CancellationToken ct = default)
    {
        var cart = await inner.GetCartAsync(userId, ct);
        if (cart.IsEmpty)
        {
            return cart;
        }

        var applied = await promo.GetAppliedAsync(userId, cart.Subtotal, cart.ProductDiscountTotal, cart.NonDiscountedSubtotal, ct);
        if (applied is { Evaluation.IsValid: true })
        {
            cart.PromoDiscountTotal = applied.Evaluation.Discount;
            // Même formule que le panier : une réduction ne rend jamais le montant des articles négatif.
            cart.Total = Math.Max(0m, cart.Subtotal - cart.ProductDiscountTotal - cart.PromoDiscountTotal) + cart.DeliveryFee;
        }

        return cart;
    }

    public Task<int> GetItemCountAsync(string userId, CancellationToken ct = default)
        => inner.GetItemCountAsync(userId, ct);

    public Task<CartResult> AddAsync(string userId, int variantId, int quantity, CancellationToken ct = default)
        => inner.AddAsync(userId, variantId, quantity, ct);

    public Task<CartResult> UpdateQuantityAsync(string userId, int cartItemId, int quantity, CancellationToken ct = default)
        => inner.UpdateQuantityAsync(userId, cartItemId, quantity, ct);

    public Task<CartResult> RemoveAsync(string userId, int cartItemId, CancellationToken ct = default)
        => inner.RemoveAsync(userId, cartItemId, ct);

    public async Task ClearAsync(string userId, CancellationToken ct = default)
    {
        await inner.ClearAsync(userId, ct);
        // Panier vidé (commande passée) : le code ne reste pas accroché au prochain panier.
        await promo.RemoveAsync(userId, ct);
    }
}
