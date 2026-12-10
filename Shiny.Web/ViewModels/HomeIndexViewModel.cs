using Shiny.Web.Services.Catalog;

namespace Shiny.Web.ViewModels;

public class HomeIndexViewModel
{
    public IReadOnlyList<ProductCardViewModel> Latest { get; set; } = [];

    /// <summary>Partie 5 : produits en solde aujourd'hui.</summary>
    public IReadOnlyList<ProductCardViewModel> OnSale { get; set; } = [];
    /// <summary>Partie 7 (lot B) : les plus vendus (vide tant qu'aucune commande n'est livrée).</summary>
    public IReadOnlyList<ProductCardViewModel> BestSellers { get; set; } = [];

    /// <summary>Partie 7 (lot B) : suggestions du client connecté, avec leur titre honnête.</summary>
    public IReadOnlyList<ProductCardViewModel> Suggestions { get; set; } = [];
    public string? SuggestionsTitle { get; set; }

    public IReadOnlyList<CategorySummary> Categories { get; set; } = [];
}
