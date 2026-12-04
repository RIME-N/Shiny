using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Shiny.Web.Models.Entities;
using Shiny.Web.Services.Carts;
using Shiny.Web.Services.Favorites;
using Shiny.Web.ViewModels.Favorites;

namespace Shiny.Web.Controllers;

/// <summary>Favoris du client connecté (cahier des charges, § 6).</summary>
[Authorize]
[AutoValidateAntiforgeryToken]
public class FavoritesController(IFavoriteService favorites, UserManager<ApplicationUser> userManager) : Controller
{
    private const int MaxTransferItems = 50;

    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var userId = userManager.GetUserId(User);
        return userId is null ? Challenge() : View(await favorites.GetAsync(userId, ct));
    }

    /// <summary>Cœur : ajoute ou retire. Répond en JSON au JavaScript, et redirige sans JavaScript.</summary>
    [HttpPost]
    public async Task<IActionResult> Toggle(int productId, string? returnUrl, CancellationToken ct)
    {
        var userId = userManager.GetUserId(User);
        if (userId is null)
        {
            return Challenge();
        }

        var result = await favorites.ToggleAsync(userId, productId, ct);

        if (Request.Headers["X-Requested-With"] == "fetch")
        {
            return Json(new { ok = result.Succeeded, isFavorite = result.IsFavorite, count = result.Count, message = result.Message });
        }

        TempData[CartController.MessageKey] = result.Message;
        TempData[CartController.MessageTypeKey] = result.Type.ToString();

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return LocalRedirect(returnUrl);
        }

        return RedirectToAction("Details", "Catalog", new { area = "", id = productId });
    }

    /// <summary>Un favori (bouton d'une carte) ou plusieurs (cases cochées) vers le panier ; les favoris restent.</summary>
    [HttpPost]
    public async Task<IActionResult> Transfer([FromForm] FavoriteTransferForm form, CancellationToken ct)
    {
        var userId = userManager.GetUserId(User);
        if (userId is null)
        {
            return Challenge();
        }

        var inputs = form.Items.Take(MaxTransferItems);
        inputs = form.Only > 0
            ? inputs.Where(i => i.ProductId == form.Only)
            : inputs.Where(i => i.Selected);

        var result = await favorites.TransferToCartAsync(
            userId,
            inputs.Select(i => new FavoriteTransferRequest(i.ProductId, i.VariantId, i.Quantity)).ToList(),
            ct);

        TempData[CartController.MessageKey] = result.Message;
        TempData[CartController.MessageTypeKey] = result.Type.ToString();

        return result.Succeeded && form.Only == 0 && result.Type == CartMessageType.Success
            ? RedirectToAction("Index", "Cart")
            : RedirectToAction(nameof(Index));
    }
}
