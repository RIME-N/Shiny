using Shiny.Web.Models;
using Shiny.Web.Models.Entities;
using Shiny.Web.Services.Pricing;
using Shiny.Web.ViewModels;

namespace Shiny.Web.Services.Catalog;

/// <summary>Transforme les entités en ViewModels : les vues ne manipulent jamais les entités.</summary>
public static class ProductMapper
{
    private const int NewProductDays = 14;
    private const int MaxQuantityPerLine = 10;

    /// <param name="discount">Solde en cours (partie 5), ou null : prix normal.</param>
    public static ProductCardViewModel ToCard(Product p, ActiveDiscount? discount = null)
    {
        var active = p.Variants.Where(v => v.IsActive).OrderBy(v => v.Id).ToList();
        var price = discount?.Apply(p.BasePrice) ?? p.BasePrice;
        var onSale = price < p.BasePrice;

        return new ProductCardViewModel
        {
            Id = p.Id,
            Name = p.Name,
            ShortDescription = p.ShortDescription,
            CategoryId = p.CategoryId,
            CategoryName = p.Category?.Name ?? string.Empty,
            ImageUrl = ProductImageUrl.Resolve(p.MainImageUrl, p.CategoryId),
            Price = price,
            OldPrice = onSale ? p.BasePrice : null,
            DiscountPercent = onSale ? PriceRules.PercentOff(p.BasePrice, price) : null,
            InStock = active.Any(v => v.StockQuantity > 0),
            IsNew = p.CreatedAt >= DateTime.UtcNow.AddDays(-NewProductDays),
            Colors = active.Where(v => !string.IsNullOrEmpty(v.ColorCode)).Select(v => v.ColorCode!).Take(6).ToList(),
            QuickAddVariantId = active.Count == 1 && active[0].StockQuantity > 0 ? (int?)active[0].Id : null
        };
    }

    /// <param name="related">Cartes « Dans la même catégorie », déjà construites avec leurs prix.</param>
    /// <param name="discount">Solde en cours (partie 5), ou null.</param>
    public static ProductDetailsViewModel ToDetails(
        Product p, IEnumerable<ProductCardViewModel> related, ActiveDiscount? discount = null)
    {
        var variants = p.Variants
            .Where(v => v.IsActive)
            .OrderBy(v => v.Id)
            .Select(v =>
            {
                var regular = v.VariantPrice ?? p.BasePrice;
                var applied = discount?.Apply(regular) ?? regular;
                return new VariantViewModel
                {
                    Id = v.Id,
                    Name = v.VariantName,
                    ColorName = v.ColorName,
                    ColorCode = v.ColorCode,
                    Sku = v.Sku,
                    Price = applied,
                    RegularPrice = applied < regular ? regular : null,
                    ImageUrl = string.IsNullOrWhiteSpace(v.ImageUrl) ? null : ProductImageUrl.Resolve(v.ImageUrl, p.CategoryId),
                    Stock = v.StockQuantity <= 0 ? ProductStockState.OutOfStock
                          : v.StockQuantity <= v.LowStockThreshold ? ProductStockState.Low
                          : ProductStockState.InStock,
                    MaxQuantity = Math.Min(Math.Max(v.StockQuantity, 0), MaxQuantityPerLine)
                };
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
            OldPrice = discount is not null && discount.Apply(p.BasePrice) < p.BasePrice ? p.BasePrice : null,
            DiscountPercent = discount is null ? null : PriceRules.PercentOff(p.BasePrice, discount.Apply(p.BasePrice)),
            SaleEndDate = discount?.EndDate,
            Images = images,
            Variants = variants,
            Related = related.ToList()
        };
    }
}
