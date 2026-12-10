using System.Linq.Expressions;
using Shiny.Web.Models.Entities;

namespace Shiny.Web.Services.Catalog;

/// <summary>
/// Règles du catalogue, écrites une seule fois et indépendantes du fournisseur de base de données.
/// Seules des expressions simples sont utilisées pour que EF Core les traduise en SQL.
/// </summary>
public static class CatalogQuery
{
    /// <summary>Lignes de commandes livrées : la seule base des « ventes » (même règle que les statistiques).</summary>
    public static IQueryable<OrderItem> DeliveredItems(IQueryable<OrderItem> items)
        => items.Where(i => i.Order!.Status == OrderStatus.Delivered);

    /// <param name="deliveredItems">Lignes de commandes livrées, nécessaires au tri par popularité (partie 7, lot B).</param>
    public static IQueryable<Product> Apply(IQueryable<Product> source, CatalogFilter filter, IQueryable<OrderItem>? deliveredItems = null)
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

        var today = filter.Today;

        // Partie 5 : produits en solde aujourd'hui.
        if (filter.OnSaleOnly)
        {
            query = query.Where(p => p.Discounts.Any(d => d.IsActive && d.StartDate <= today && d.EndDate >= today));
        }

        // Le prix de référence du catalogue est le prix de base, soldé s'il y a lieu (partie 5) ;
        // les variantes à prix propre sont détaillées sur la fiche.
        var price = ShownPrice(today);

        if (filter.MinPrice is decimal min)
        {
            query = query.Where(Compare(price, min, Expression.GreaterThanOrEqual));
        }

        if (filter.MaxPrice is decimal max)
        {
            query = query.Where(Compare(price, max, Expression.LessThanOrEqual));
        }

        if (filter.InStockOnly)
        {
            query = query.Where(p => p.Variants.Any(v => v.IsActive && v.StockQuantity > 0));
        }

        // Le tri secondaire par Id rend la pagination stable (pas de doublon entre deux pages).
        return filter.Sort switch
        {
            CatalogSort.PriceAsc => query.OrderBy(price).ThenBy(p => p.Id),
            CatalogSort.PriceDesc => query.OrderByDescending(price).ThenBy(p => p.Id),
            CatalogSort.NameAsc => query.OrderBy(p => p.Name).ThenBy(p => p.Id),
            CatalogSort.Popular when deliveredItems is not null => query
                .OrderByDescending(p => deliveredItems.Where(s => s.ProductId == p.Id).Sum(s => (int?)s.Quantity) ?? 0)
                .ThenByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id),
            _ => query.OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id)
        };
    }

    /// <summary>
    /// Prix affiché sur la carte, calculé par MySQL : prix de base moins la solde en cours (même formule que
    /// <c>PriceRules.ApplyDiscount</c>, sans l'arrondi, sans effet sur un tri ou une comparaison).
    /// </summary>
    internal static Expression<Func<Product, decimal>> ShownPrice(DateOnly today)
        => p => p.Discounts
                    .Where(d => d.IsActive && d.StartDate <= today && d.EndDate >= today)
                    .Select(d => (decimal?)(d.DiscountType == PromoDiscountType.Percentage
                        ? p.BasePrice - p.BasePrice * d.DiscountValue / 100m
                        : p.BasePrice - d.DiscountValue))
                    .Min()
                ?? p.BasePrice;

    /// <summary>Construit « prix >= valeur » (ou « <= ») à partir de l'expression du prix.</summary>
    private static Expression<Func<Product, bool>> Compare(
        Expression<Func<Product, decimal>> price, decimal value,
        Func<Expression, Expression, BinaryExpression> comparison)
    {
        Expression<Func<decimal>> boxed = () => value;   // paramètre SQL plutôt qu'une constante dans la requête
        return Expression.Lambda<Func<Product, bool>>(comparison(price.Body, boxed.Body), price.Parameters);
    }
}
