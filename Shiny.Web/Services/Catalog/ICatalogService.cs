using Shiny.Web.Models.Entities;

namespace Shiny.Web.Services.Catalog;

public interface ICatalogService
{
    /// <summary>Produits actifs correspondant aux critères, avec catégorie et variantes chargées.</summary>
    Task<CatalogPage> SearchAsync(CatalogFilter filter, CancellationToken ct = default);

    /// <summary>Fiche complète d'un produit actif (images et variantes comprises), ou null.</summary>
    Task<Product?> GetProductAsync(int id, CancellationToken ct = default);

    Task<IReadOnlyList<Product>> GetLatestAsync(int count, CancellationToken ct = default);

    /// <summary>Partie 5 : produits en solde aujourd'hui et en stock (accueil).</summary>
    Task<IReadOnlyList<Product>> GetOnSaleAsync(int count, CancellationToken ct = default);

    /// <summary>Partie 7 (lot B) : les plus vendus (commandes livrées), en stock. Vide s'il n'y a aucune vente.</summary>
    Task<IReadOnlyList<Product>> GetBestSellersAsync(int count, CancellationToken ct = default);

    Task<IReadOnlyList<Product>> GetRelatedAsync(int productId, int categoryId, int count, CancellationToken ct = default);

    Task<IReadOnlyList<CategorySummary>> GetCategorySummariesAsync(CancellationToken ct = default);
}
