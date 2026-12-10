using Shiny.Web.Models.Entities;

namespace Shiny.Web.Services.Recommendations;

/// <summary>Sur quoi repose la sélection : affiché tel quel au client (on ne présente pas du « personnalisé » qui ne l'est pas).</summary>
public enum SuggestionBasis
{
    /// <summary>Catégories des produits déjà achetés, produits non encore achetés.</summary>
    PurchaseHistory,

    /// <summary>Historique complété par les meilleures ventes (pas assez de produits dans ses catégories).</summary>
    PurchaseHistoryAndPopular,

    /// <summary>Aucun achat : meilleures ventes de la boutique.</summary>
    Popular,

    /// <summary>Aucune vente non plus : dernières nouveautés.</summary>
    Newest
}

public sealed record Suggestions(IReadOnlyList<Product> Products, SuggestionBasis Basis)
{
    public string Title => Basis switch
    {
        SuggestionBasis.PurchaseHistory => "Suggestions d'après vos achats",
        SuggestionBasis.PurchaseHistoryAndPopular => "Pour vous : vos achats et nos meilleures ventes",
        SuggestionBasis.Popular => "Nos meilleures ventes",
        _ => "À découvrir"
    };
}

public interface IRecommendationService
{
    /// <summary>
    /// Suggestions pour un client connecté : produits actifs et en stock des catégories qu'il a déjà achetées, jamais un produit
    /// déjà acheté. Complété par les meilleures ventes, puis les nouveautés. Une liste vide n'est renvoyée que si le catalogue est vide.
    /// </summary>
    Task<Suggestions> GetForUserAsync(string userId, int count, CancellationToken ct = default);
}
