using Microsoft.AspNetCore.Mvc;
using Shiny.Web.Services.Catalog;

namespace Shiny.Web.ViewComponents;

/// <summary>Menu déroulant « Catégories » de la barre de navigation.</summary>
public class CategoryMenuViewComponent(ICatalogService catalog, ILogger<CategoryMenuViewComponent> logger) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        try
        {
            return View(await catalog.GetCategorySummariesAsync(HttpContext.RequestAborted));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // La navigation ne doit jamais empêcher une page de s'afficher.
            logger.LogWarning(ex, "Menu des catégories indisponible.");
            return View(Array.Empty<CategorySummary>() as IReadOnlyList<CategorySummary>);
        }
    }
}
