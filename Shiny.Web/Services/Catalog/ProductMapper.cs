using Shiny.Web.Models;
using Shiny.Web.Models.Entities;
using Shiny.Web.ViewModels;

namespace Shiny.Web.Services.Catalog;

/// <summary>Transforme les entités en ViewModels : les vues ne manipulent jamais les entités.</summary>
public static class ProductMapper
{
    private const int NewProductDays = 14;
    private const int MaxQuantityPerLine = 10;

    public static ProductCardViewModel ToCard(Product p)
    {
        var active = p.Variants.Where(v => v.IsActive).OrderBy(v => v.Id).ToList();

        return new ProductCardViewModel
        {
            Id = p.Id,
            Name = p.Name,
            ShortDescription = p.ShortDescription,
            CategoryId = p.CategoryId,
            CategoryName = p.Category?.Name ?? string.Empty,
            ImageUrl = ProductImageUrl.Resolve(p.MainImageUrl, p.CategoryId),
            Price = p.BasePrice,
            InStock = active.Any(v => v.StockQuantity > 0),
            IsNew = p.CreatedAt >= DateTime.UtcNow.AddDays(-NewProductDays),
            Colors = active.Where(v => !string.IsNullOrEmpty(v.ColorCode)).Select(v => v.ColorCode!).Take(6).ToList(),
            QuickAddVariantId = active.Count == 1 && active[0].StockQuantity > 0 ? (int?)active[0].Id : null
        };
    }

    public static ProductDetailsViewModel ToDetails(Product p, IEnumerable<Product> related)
    {
        var variants = p.Variants
            .Where(v => v.IsActive)
            .OrderBy(v => v.Id)
            .Select(v => new VariantViewModel
            {
                Id = v.Id,
                Name = v.VariantName,
                ColorName = v.ColorName,
                ColorCode = v.ColorCode,
                Sku = v.Sku,
                Price = v.VariantPrice ?? p.BasePrice,
                ImageUrl = string.IsNullOrWhiteSpace(v.ImageUrl) ? null : ProductImageUrl.Resolve(v.ImageUrl, p.CategoryId),
                Stock = v.StockQuantity <= 0 ? ProductStockState.OutOfStock
                      : v.StockQuantity <= v.LowStockThreshold ? ProductStockState.Low
                      : ProductStockState.InStock,
                MaxQuantity = Math.Min(Math.Max(v.StockQuantity, 0), MaxQuantityPerLine)
            })
            .ToList();

        // Image principale d'abord, puis l'ordre d'affichage ; à défaut, MainImageUrl, puis le visuel de la catégorie.
        var images = p.Images
            .OrderByDescending(i => i.IsPrimary)
            .ThenBy(i => i.DisplayOrder)
            .ThenBy(i => i.Id)
            .Select(i => ProductImageUrl.Resolve(i.ImageUrl, p.CategoryId))
            .ToList();

        if (images.Count == 0)
        {
            images.Add(ProductImageUrl.Resolve(p.MainImageUrl, p.CategoryId));
        }

        return new ProductDetailsViewModel
        {
            Id = p.Id,
            Name = p.Name,
            ShortDescription = p.ShortDescription,
            Description = p.Description,
            CategoryId = p.CategoryId,
            CategoryName = p.Category?.Name ?? string.Empty,
            IsNew = p.CreatedAt >= DateTime.UtcNow.AddDays(-NewProductDays),
            BasePrice = p.BasePrice,
            Images = images,
            Variants = variants,
            Related = related.Select(ToCard).ToList()
        };
    }
}
