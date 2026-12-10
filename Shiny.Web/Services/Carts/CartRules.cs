using Shiny.Web.Models.Entities;

namespace Shiny.Web.Services.Carts;

/// <summary>Règles du panier réunies au même endroit (et faciles à tester en partie 10).</summary>
public static class CartRules
{
    /// <summary>Quantité maximale d'une même variante dans le panier (identique au sélecteur de la fiche produit).</summary>
    public const int MaxQuantityPerLine = 10;

    /// <summary>
    /// Une variante est achetable si elle-même, son produit et sa catégorie sont actifs.
    /// Il faut avoir chargé <c>Product</c> et <c>Product.Category</c>.
    /// </summary>
    public static bool IsPurchasable(ProductVariant variant)
        => variant.IsActive
           && variant.Product is { IsActive: true } product
           && product.Category is { IsActive: true };

    /// <summary>Quantité maximale autorisée pour cette variante : le stock, plafonné à <see cref="MaxQuantityPerLine"/>.</summary>
    public static int MaxQuantity(int stockQuantity)
        => Math.Clamp(stockQuantity, 0, MaxQuantityPerLine);

    /// <summary>
    /// Prix unitaire normal : prix propre de la variante, sinon prix de base du produit.
    /// Les soldes (partie 5) s'appliquent ensuite avec <c>ActiveDiscount.Apply</c> (voir <c>IPriceService</c>).
    /// </summary>
    public static decimal UnitPrice(decimal? variantPrice, decimal basePrice)
        => decimal.Round(variantPrice ?? basePrice, 3, MidpointRounding.AwayFromZero);
}
