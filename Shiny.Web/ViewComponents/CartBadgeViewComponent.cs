using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Shiny.Web.Models.Entities;
using Shiny.Web.Services.Carts;

namespace Shiny.Web.ViewComponents;

/// <summary>Lien « Panier » du menu, avec le nombre d'articles pour un client connecté.</summary>
public class CartBadgeViewComponent(
    ICartService cart,
    UserManager<ApplicationUser> userManager,
    ILogger<CartBadgeViewComponent> logger) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        var count = 0;
        var userId = UserClaimsPrincipal.Identity?.IsAuthenticated == true
            ? userManager.GetUserId(UserClaimsPrincipal)
            : null;

        if (userId is not null)
        {
            try
            {
                count = await cart.GetItemCountAsync(userId, HttpContext.RequestAborted);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // La navigation ne doit jamais empêcher une page de s'afficher.
                logger.LogWarning(ex, "Nombre d'articles du panier indisponible.");
            }
        }

        return View(count);
    }
}
