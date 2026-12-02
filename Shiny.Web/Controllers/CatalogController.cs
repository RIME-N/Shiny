using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Shiny.Web.Services.Catalog;
using Shiny.Web.ViewModels;

namespace Shiny.Web.Controllers;

/// <summary>Catalogue public : liste (recherche, filtres, tri, pagination) et fiche produit.</summary>
public class CatalogController(ICatalogService catalog, ILogger<CatalogController> logger) : Controller
{
    public async Task<IActionResult> Index([FromQuery] CatalogRequest request, CancellationToken ct)
    {
        var minPrice = ParsePrice(request.MinPrice);
        var maxPrice = ParsePrice(request.MaxPrice);
        if (minPrice.HasValue && maxPrice.HasValue && minPrice > maxPrice)
        {
            (minPrice, maxPrice) = (maxPrice, minPrice);
        }

        var sort = CatalogIndexViewModel.ParseSort(request.Sort);

        var filter = new CatalogFilter
        {
            Query = request.Query?.Trim(),
            CategoryId = request.CategoryId,
            MinPrice = minPrice,
            MaxPrice = maxPrice,
            InStockOnly = request.InStockOnly,
            Sort = sort,
            Page = Math.Max(1, request.Page)
        };

        CatalogPage page;
        IReadOnlyList<CategorySummary> categories;
        try
        {
            page = await catalog.SearchAsync(filter, ct);
            categories = await catalog.GetCategorySummariesAsync(ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Catalogue indisponible.");
            return StatusCode(StatusCodes.Status500InternalServerError, "Le catalogue est momentanément indisponible.");
        }

        var model = new CatalogIndexViewModel
        {
            Items = page.Items.Select(ProductMapper.ToCard).ToList(),
            Categories = categories,
            Query = filter.Query,
            CategoryId = filter.CategoryId,
            CategoryName = categories.FirstOrDefault(c => c.Id == filter.CategoryId)?.Name,
            MinPrice = minPrice?.ToString(CultureInfo.InvariantCulture),
            MaxPrice = maxPrice?.ToString(CultureInfo.InvariantCulture),
            InStockOnly = filter.InStockOnly,
            Sort = sort,
            Page = page.Page,
            TotalPages = page.TotalPages,
            TotalCount = page.TotalCount
        };

        // Page demandée au-delà de la dernière : on revient à la dernière en gardant les critères.
        if (page.TotalPages > 0 && filter.Page > page.TotalPages)
        {
            return RedirectToAction(nameof(Index), model.RouteValues(page.TotalPages));
        }

        return View(model);
    }

    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var product = await catalog.GetProductAsync(id, ct);
        if (product is null)
        {
            return NotFound();
        }

        var related = await catalog.GetRelatedAsync(product.Id, product.CategoryId, 4, ct);
        return View(ProductMapper.ToDetails(product, related));
    }

    /// <summary>Lit un prix saisi avec « . » ou « , » ; ignore les valeurs négatives ou absurdes.</summary>
    internal static decimal? ParsePrice(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var normalized = text.Trim().Replace(" ", "").Replace(',', '.');
        if (decimal.TryParse(normalized, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value)
            && value >= 0 && value <= 1_000_000m)
        {
            return Math.Round(value, 3);
        }

        return null;
    }
}
