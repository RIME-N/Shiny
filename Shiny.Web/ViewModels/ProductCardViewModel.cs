namespace Shiny.Web.ViewModels;

/// <summary>Carte produit (catalogue, accueil, produits associés).</summary>
public class ProductCardViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? ShortDescription { get; set; }
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string ImageUrl { get; set; } = string.Empty;

    /// <summary>Prix à afficher.</summary>
    public decimal Price { get; set; }

    // Prêts pour les soldes (partie 4) : tant qu'ils sont null, aucun prix barré n'est affiché.
    public decimal? OldPrice { get; set; }
    public int? DiscountPercent { get; set; }

    public bool InStock { get; set; }
    public bool IsNew { get; set; }

    /// <summary>Codes couleur des variantes actives (pastilles sur la carte).</summary>
    public IReadOnlyList<string> Colors { get; set; } = [];
}
