namespace Shiny.Web.ViewModels;

public enum ProductStockState
{
    InStock,
    Low,
    OutOfStock
}

public class VariantViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? ColorName { get; set; }
    public string? ColorCode { get; set; }
    public string Sku { get; set; } = string.Empty;
    /// <summary>Prix appliqué (soldé si une solde est en cours).</summary>
    public decimal Price { get; set; }

    /// <summary>Partie 5 : prix normal barré, seulement pendant une solde.</summary>
    public decimal? RegularPrice { get; set; }

    public string? ImageUrl { get; set; }
    public ProductStockState Stock { get; set; }

    /// <summary>Quantité maximale proposée dans le sélecteur (le stock exact n'est pas affiché).</summary>
    public int MaxQuantity { get; set; }

    public string StockText => Stock switch
    {
        ProductStockState.OutOfStock => "Rupture de stock",
        ProductStockState.Low => $"Plus que {MaxQuantity} en stock",
        _ => "En stock"
    };
}

public class ProductDetailsViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? ShortDescription { get; set; }
    public string Description { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public bool IsNew { get; set; }

    public decimal BasePrice { get; set; }

    // Soldes (partie 5) : null hors solde.
    public decimal? OldPrice { get; set; }
    public int? DiscountPercent { get; set; }
    public DateOnly? SaleEndDate { get; set; }

    // Avis (partie 7)
    public double? AverageRating { get; set; }
    public int ReviewCount { get; set; }

    public IReadOnlyList<string> Images { get; set; } = [];
    public IReadOnlyList<VariantViewModel> Variants { get; set; } = [];
    public IReadOnlyList<ProductCardViewModel> Related { get; set; } = [];

    public bool InStock => Variants.Any(v => v.Stock != ProductStockState.OutOfStock);

    /// <summary>Plusieurs variantes : le client doit en choisir une avant d'acheter.</summary>
    public bool NeedsVariantChoice => Variants.Count > 1;

    public decimal MinPrice => Variants.Count == 0 ? BasePrice : Variants.Min(v => v.Price);
    public decimal MaxPrice => Variants.Count == 0 ? BasePrice : Variants.Max(v => v.Price);
    public bool PricesDiffer => MinPrice != MaxPrice;
}
