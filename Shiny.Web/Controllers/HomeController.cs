using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Shiny.Web.Models;
using System.Security.Claims;
using Shiny.Web.Services.Catalog;
using Shiny.Web.Services.Recommendations;
using Shiny.Web.ViewModels;

namespace Shiny.Web.Controllers;

public class HomeController(
    ICatalogService catalog,
    IRecommendationService recommendations,
    ProductViewFactory views,
    ILogger<HomeController> logger) : Controller
{
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var model = new HomeIndexViewModel();

        // La page d'accueil doit s'afficher même si la base est indisponible.
        try
        {
            model.Latest = await views.ToCardsAsync(await catalog.GetLatestAsync(8, ct), ct);
            model.OnSale = await views.ToCardsAsync(await catalog.GetOnSaleAsync(8, ct), ct);
            model.BestSellers = await views.ToCardsAsync(await catalog.GetBestSellersAsync(4, ct), ct);

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId is not null)
            {
                var suggestions = await recommendations.GetForUserAsync(userId, 4, ct);
                model.Suggestions = await views.ToCardsAsync(suggestions.Products, ct);
                model.SuggestionsTitle = suggestions.Title;
            }

            model.Categories = await catalog.GetCategorySummariesAsync(ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Nouveautés indisponibles sur la page d'accueil.");
        }

        return View(model);
    }

    // Ancienne adresse conservée : la page vit maintenant dans InfoController.
    public IActionResult Privacy() => RedirectToActionPermanent("Privacy", "Info");

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }

    /// <summary>Page affichée pour les codes 404, 403, etc. (UseStatusCodePagesWithReExecute).</summary>
    [Route("Home/StatusPage")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult StatusPage(int code = 404)
    {
        ViewData["Code"] = code;
        return View();
    }
}
