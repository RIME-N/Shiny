using Shiny.Web.Models.Entities;

namespace Shiny.Web.Services.Catalog;

/// <summary>
/// Règles du catalogue, écrites une seule fois et indépendantes du fournisseur de base de données.
/// Seules des expressions simples sont utilisées pour que EF Core les traduise en SQL.
/// </summary>
public static class CatalogQuery
{
    public static IQueryable<Product> Apply(IQueryable<Product> source, CatalogFilter filter)
    {
        // Un produit n'est visible que s'il est actif ET que sa catégorie l'est aussi.
        var query = source.Where(p => p.IsActive && p.Category!.IsActive);

        if (filter.CategoryId is int categoryId)
        {
            query = query.Where(p => p.CategoryId == categoryId);
        }

        foreach (var term in filter.SearchTerms)
        {
            var t = term;
            query = query.Where(p =>
                p.Name.Contains(t)
                || (p.ShortDescription != null && p.ShortDescription.Contains(t))
                || p.Description.Contains(t));
        }

        // Le prix de référence du catalogue est le prix de base ; les variantes à prix propre sont détaillées sur la fiche.
        if (filter.MinPrice is decimal min)
        {
            query = query.Where(p => p.BasePrice >= min);
        }

        if (filter.MaxPrice is decimal max)
        {
            query = query.Where(p => p.BasePrice <= max);
        }

        if (filter.InStockOnly)
        {
            query = query.Where(p => p.Variants.Any(v => v.IsActive && v.StockQuantity > 0));
        }

        // Le tri secondaire par Id rend la pagination stable (pas de doublon entre deux pages).
        return filter.Sort switch
        {
            CatalogSort.PriceAsc => query.OrderBy(p => p.BasePrice).ThenBy(p => p.Id),
            CatalogSort.PriceDesc => query.OrderByDescending(p => p.BasePrice).ThenBy(p => p.Id),
            CatalogSort.NameAsc => query.OrderBy(p => p.Name).ThenBy(p => p.Id),
            _ => query.OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id)
        };
    }
}
