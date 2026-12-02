using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Shiny.Web.Models;
using Shiny.Web.Services.Catalog;
using Shiny.Web.ViewModels;

namespace Shiny.Web.Controllers;

public class HomeController(ICatalogService catalog, ILogger<HomeController> logger) : Controller
{
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var model = new HomeIndexViewModel();

        // La page d'accueil doit s'afficher même si la base est indisponible.
        try
        {
            model.Latest = (await catalog.GetLatestAsync(8, ct)).Select(ProductMapper.ToCard).ToList();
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
