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

    /// <summary>Prix à afficher (soldé pendant une solde).</summary>
    public decimal Price { get; set; }

    // Soldes (partie 5) : null hors solde, sinon prix normal barré et pourcentage.
    public decimal? OldPrice { get; set; }
    public int? DiscountPercent { get; set; }

    // Avis (partie 7) : null s'il n'y a aucun avis visible.
    public double? AverageRating { get; set; }
    public int ReviewCount { get; set; }

    public bool InStock { get; set; }
    public bool IsNew { get; set; }

    /// <summary>Codes couleur des variantes actives (pastilles sur la carte).</summary>
    public IReadOnlyList<string> Colors { get; set; } = [];

    /// <summary>
    /// Partie 4 (panier) : identifiant de l'unique variante active et en stock, pour le bouton « Ajouter » de la carte.
    /// Null si le produit a plusieurs variantes (le choix se fait sur la fiche) ou s'il est en rupture.
    /// </summary>
    public int? QuickAddVariantId { get; set; }
}
