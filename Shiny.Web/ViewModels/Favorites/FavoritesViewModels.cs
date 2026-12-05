namespace Shiny.Web.ViewModels.Favorites;

public enum FavoriteAvailability
{
    Available,
    OutOfStock,

    /// <summary>Produit ou catégorie désactivé, ou plus aucune variante active.</summary>
    Unavailable
}

public class FavoriteVariantOption
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? ColorCode { get; set; }
    public decimal UnitPrice { get; set; }

    /// <summary>Stock disponible plafonné à 10 (comme le panier).</summary>
    public int MaxQuantity { get; set; }

    public bool InStock => MaxQuantity > 0;
}

/// <summary>Une carte de la page Mes favoris.</summary>
public class FavoriteItemViewModel
{
    public int ProductId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string ImageUrl { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public bool PricesDiffer { get; set; }
    public FavoriteAvailability Availability { get; set; }
    public IReadOnlyList<FavoriteVariantOption> Variants { get; set; } = [];
    public DateTime AddedAt { get; set; }

    public bool CanAddToCart => Availability == FavoriteAvailability.Available;
    public bool NeedsVariantChoice => Variants.Count > 1;

    public string AvailabilityText => Availability switch
    {
        FavoriteAvailability.Available => "En stock",
        FavoriteAvailability.OutOfStock => "Rupture de stock",
        _ => "Plus disponible"
    };
}

public class FavoritesViewModel
{
    public IReadOnlyList<FavoriteItemViewModel> Items { get; set; } = [];
    public int Count => Items.Count;
    public int AvailableCount => Items.Count(i => i.CanAddToCart);
}

/// <summary>Formulaire de transfert vers le panier (un favori ou plusieurs).</summary>
public class FavoriteTransferForm
{
    public List<FavoriteTransferInput> Items { get; set; } = [];

    /// <summary>Si &gt; 0 : seul ce produit est ajouté (bouton « Ajouter au panier » d'une carte).</summary>
    public int Only { get; set; }
}

public class FavoriteTransferInput
{
    public int ProductId { get; set; }
    public int VariantId { get; set; }
    public int Quantity { get; set; } = 1;
    public bool Selected { get; set; }
}
