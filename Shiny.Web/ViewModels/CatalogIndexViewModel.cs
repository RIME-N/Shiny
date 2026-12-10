using Shiny.Web.Services.Catalog;

namespace Shiny.Web.ViewModels;

/// <summary>Valeurs reçues dans l'URL du catalogue (noms courts pour des liens lisibles).</summary>
public class CatalogRequest
{
    [Microsoft.AspNetCore.Mvc.FromQuery(Name = "q")]
    public string? Query { get; set; }

    [Microsoft.AspNetCore.Mvc.FromQuery(Name = "category")]
    public int? CategoryId { get; set; }

    // Reçus en texte puis lus avec la culture invariante : le serveur peut être en français (virgule).
    [Microsoft.AspNetCore.Mvc.FromQuery(Name = "min")]
    public string? MinPrice { get; set; }

    [Microsoft.AspNetCore.Mvc.FromQuery(Name = "max")]
    public string? MaxPrice { get; set; }

    [Microsoft.AspNetCore.Mvc.FromQuery(Name = "stock")]
    public bool InStockOnly { get; set; }

    /// <summary>Partie 5 : produits en promotion uniquement.</summary>
    [Microsoft.AspNetCore.Mvc.FromQuery(Name = "promo")]
    public bool OnSaleOnly { get; set; }

    [Microsoft.AspNetCore.Mvc.FromQuery(Name = "sort")]
    public string? Sort { get; set; }

    [Microsoft.AspNetCore.Mvc.FromQuery(Name = "page")]
    public int Page { get; set; } = 1;
}

public class CatalogIndexViewModel
{
    public IReadOnlyList<ProductCardViewModel> Items { get; set; } = [];
    public IReadOnlyList<CategorySummary> Categories { get; set; } = [];

    public string? Query { get; set; }
    public int? CategoryId { get; set; }
    public string? CategoryName { get; set; }
    public string? MinPrice { get; set; }
    public string? MaxPrice { get; set; }
    public bool InStockOnly { get; set; }
    public bool OnSaleOnly { get; set; }
    public CatalogSort Sort { get; set; } = CatalogSort.Newest;

    /// <summary>Partie 5 : page « Soldes » (/Catalog/Sales) plutôt que la boutique.</summary>
    public bool IsSalesPage { get; set; }

    /// <summary>Action utilisée par les liens de pagination et le formulaire de filtres.</summary>
    public string Action => IsSalesPage ? "Sales" : "Index";

    public int Page { get; set; } = 1;
    public int TotalPages { get; set; }
    public int TotalCount { get; set; }

    public bool HasActiveFilters =>
        !string.IsNullOrWhiteSpace(Query) || CategoryId.HasValue
        || !string.IsNullOrWhiteSpace(MinPrice) || !string.IsNullOrWhiteSpace(MaxPrice) || InStockOnly
        || (OnSaleOnly && !IsSalesPage);

    /// <summary>Paramètres d'URL conservés d'une page à l'autre (critères + page demandée).</summary>
    public Dictionary<string, string> RouteValues(int page)
    {
        var values = new Dictionary<string, string>();

        if (!string.IsNullOrWhiteSpace(Query)) values["q"] = Query.Trim();
        if (CategoryId.HasValue) values["category"] = CategoryId.Value.ToString();
        if (!string.IsNullOrWhiteSpace(MinPrice)) values["min"] = MinPrice;
        if (!string.IsNullOrWhiteSpace(MaxPrice)) values["max"] = MaxPrice;
        if (InStockOnly) values["stock"] = "true";
        if (OnSaleOnly && !IsSalesPage) values["promo"] = "true";
        if (Sort != CatalogSort.Newest) values["sort"] = SortKey(Sort);
        if (page > 1) values["page"] = page.ToString();

        return values;
    }

    public static string SortKey(CatalogSort sort) => sort switch
    {
        CatalogSort.PriceAsc => "price-asc",
        CatalogSort.PriceDesc => "price-desc",
        CatalogSort.NameAsc => "name",
        CatalogSort.Popular => "popular",
        _ => "newest"
    };

    public static CatalogSort ParseSort(string? key) => key switch
    {
        "price-asc" => CatalogSort.PriceAsc,
        "price-desc" => CatalogSort.PriceDesc,
        "name" => CatalogSort.NameAsc,
        "popular" => CatalogSort.Popular,
        _ => CatalogSort.Newest
    };
}
