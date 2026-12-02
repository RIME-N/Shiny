using Shiny.Web.Models.Entities;

namespace Shiny.Web.Services.Catalog;

public interface ICatalogService
{
    /// <summary>Produits actifs correspondant aux critères, avec catégorie et variantes chargées.</summary>
    Task<CatalogPage> SearchAsync(CatalogFilter filter, CancellationToken ct = default);

    /// <summary>Fiche complète d'un produit actif (images et variantes comprises), ou null.</summary>
    Task<Product?> GetProductAsync(int id, CancellationToken ct = default);

    Task<IReadOnlyList<Product>> GetLatestAsync(int count, CancellationToken ct = default);

    Task<IReadOnlyList<Product>> GetRelatedAsync(int productId, int categoryId, int count, CancellationToken ct = default);

    Task<IReadOnlyList<CategorySummary>> GetCategorySummariesAsync(CancellationToken ct = default);
}
