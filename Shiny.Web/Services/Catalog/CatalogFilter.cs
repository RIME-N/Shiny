using Shiny.Web.Models.Entities;

namespace Shiny.Web.Services.Catalog;

public enum CatalogSort
{
    Newest,
    PriceAsc,
    PriceDesc,
    NameAsc,

    /// <summary>Partie 7 (lot B) : les plus vendus d'abord (commandes livrées).</summary>
    Popular
}

/// <summary>Critères du catalogue. Les filtres et le tri se combinent.</summary>
public sealed class CatalogFilter
{
    public const int DefaultPageSize = 12;
    private const int MaxTerms = 5;
    private const int MaxTermLength = 50;

    public string? Query { get; set; }
    public int? CategoryId { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public bool InStockOnly { get; set; }

    /// <summary>Partie 5 : seulement les produits dont une solde est en cours.</summary>
    public bool OnSaleOnly { get; set; }

    /// <summary>
    /// Jour de référence des soldes (heure de Tunisie), rempli par <see cref="CatalogService"/>.
    /// Sert au filtre « en promotion » et au prix soldé utilisé pour le filtre et le tri par prix.
    /// </summary>
    public DateOnly Today { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow);

    public CatalogSort Sort { get; set; } = CatalogSort.Newest;
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = DefaultPageSize;

    /// <summary>Mots de la recherche : chacun doit se retrouver dans le nom ou la description.</summary>
    public IReadOnlyList<string> SearchTerms =>
        (Query ?? string.Empty)
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .Select(t => t.Length > MaxTermLength ? t[..MaxTermLength] : t)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(MaxTerms)
            .ToList();
}

public sealed record CatalogPage(IReadOnlyList<Product> Items, int TotalCount, int Page, int PageSize)
{
    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
}

public sealed record CategorySummary(int Id, string Name, string? Description, int ProductCount);
