using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Shiny.Web.Services.Reviews;

namespace Shiny.Web.ViewComponents;

/// <summary>Section « Avis » de la fiche produit.</summary>
public class ProductReviewsViewComponent(IReviewService reviews) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync(int productId)
    {
        var userId = UserClaimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier);
        int.TryParse(Request.Query["reviewsPage"], out var page);
        return View(await reviews.GetForProductAsync(productId, userId, Math.Max(1, page), HttpContext.RequestAborted));
    }
}
