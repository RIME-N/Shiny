using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Shiny.Web.Services.Catalog;
using Shiny.Web.ViewModels;

namespace Shiny.Web.Controllers;

/// <summary>Catalogue public : liste (recherche, filtres, tri, pagination), page Soldes et fiche produit.</summary>
public class CatalogController(
    ICatalogService catalog,
    ProductViewFactory views,
    ILogger<CatalogController> logger) : Controller
{
    public Task<IActionResult> Index([FromQuery] CatalogRequest request, CancellationToken ct)
        => ListAsync(request, isSalesPage: false, ct);

    /// <summary>Partie 5 : tous les produits en solde, avec les mêmes filtres et tris que la boutique (§ 7.2).</summary>
    public Task<IActionResult> Sales([FromQuery] CatalogRequest request, CancellationToken ct)
    {
        request.OnSaleOnly = true;
        return ListAsync(request, isSalesPage: true, ct);
    }

    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var product = await catalog.GetProductAsync(id, ct);
        if (product is null)
        {
            return NotFound();
        }

        var related = await catalog.GetRelatedAsync(product.Id, product.CategoryId, 4, ct);
        return View(await views.ToDetailsAsync(product, related, ct));
    }

    private async Task<IActionResult> ListAsync(CatalogRequest request, bool isSalesPage, CancellationToken ct)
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
            OnSaleOnly = request.OnSaleOnly,
            Sort = sort,
            Page = Math.Max(1, request.Page)
        };

        CatalogPage page;
        IReadOnlyList<CategorySummary> categories;
        IReadOnlyList<ProductCardViewModel> cards;
        try
        {
            page = await catalog.SearchAsync(filter, ct);
            categories = await catalog.GetCategorySummariesAsync(ct);
            cards = await views.ToCardsAsync(page.Items, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Catalogue indisponible.");
            return StatusCode(StatusCodes.Status500InternalServerError, "Le catalogue est momentanément indisponible.");
        }

        var model = new CatalogIndexViewModel
        {
            Items = cards,
            Categories = categories,
            Query = filter.Query,
            CategoryId = filter.CategoryId,
            CategoryName = categories.FirstOrDefault(c => c.Id == filter.CategoryId)?.Name,
            MinPrice = minPrice?.ToString(CultureInfo.InvariantCulture),
            MaxPrice = maxPrice?.ToString(CultureInfo.InvariantCulture),
            InStockOnly = filter.InStockOnly,
            OnSaleOnly = filter.OnSaleOnly,
            IsSalesPage = isSalesPage,
            Sort = sort,
            Page = page.Page,
            TotalPages = page.TotalPages,
            TotalCount = page.TotalCount
        };

        // Page demandée au-delà de la dernière : on revient à la dernière en gardant les critères.
        if (page.TotalPages > 0 && filter.Page > page.TotalPages)
        {
            return RedirectToAction(model.Action, model.RouteValues(page.TotalPages));
        }

        return View("Index", model);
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
