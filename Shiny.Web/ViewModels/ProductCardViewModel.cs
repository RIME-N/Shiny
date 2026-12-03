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

    /// <summary>
    /// Partie 4 (panier) : identifiant de l'unique variante active et en stock, pour le bouton « Ajouter » de la carte.
    /// Null si le produit a plusieurs variantes (le choix se fait sur la fiche) ou s'il est en rupture.
    /// </summary>
    public int? QuickAddVariantId { get; set; }
}
