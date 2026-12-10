using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Shiny.Web.Models.Entities;
using Shiny.Web.Services.Carts;
using Shiny.Web.Services.Promo;

namespace Shiny.Web.Controllers;

/// <summary>Saisie et retrait d'un code promo dans le panier. Le montant de la réduction est toujours calculé par le serveur.</summary>
[Authorize]
[AutoValidateAntiforgeryToken]
public class PromoController(
    IPromoCodeService promo,
    ICartService cart,
    IMemoryCache cache,
    UserManager<ApplicationUser> userManager) : Controller
{
    // Anti-devinette : après 8 refus en 10 minutes, on bloque les essais pendant le reste de la fenêtre.
    private const int MaxFailures = 8;
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(10);

    [HttpPost]
    public async Task<IActionResult> Apply(string? code, CancellationToken ct)
    {
        var userId = userManager.GetUserId(User);
        if (userId is null)
        {
            return Challenge();
        }

        var key = $"promo-fail:{userId}";
        var failures = cache.TryGetValue(key, out int n) ? n : 0;
        if (failures >= MaxFailures)
        {
            return Notify(CartMessageType.Error, "Trop d'essais de codes refusés. Réessayez dans quelques minutes.");
        }

        var current = await cart.GetCartAsync(userId, ct);
        if (current.IsEmpty)
        {
            return Notify(CartMessageType.Error, "Votre panier est vide : ajoutez des articles avant d'utiliser un code.");
        }

        var result = await promo.ApplyAsync(userId, code, current.Subtotal, current.ProductDiscountTotal, current.NonDiscountedSubtotal, ct);
        if (!result.IsValid)
        {
            cache.Set(key, failures + 1, Window);
            return Notify(CartMessageType.Error, result.Message);
        }

        cache.Remove(key);
        return Notify(CartMessageType.Success, result.Message);
    }

    [HttpPost]
    public async Task<IActionResult> Remove(CancellationToken ct)
    {
        var userId = userManager.GetUserId(User);
        if (userId is null)
        {
            return Challenge();
        }

        await promo.RemoveAsync(userId, ct);
        return Notify(CartMessageType.Success, "Le code promo a été retiré de votre panier.");
    }

    private IActionResult Notify(CartMessageType type, string message)
    {
        TempData[CartController.MessageKey] = message;
        TempData[CartController.MessageTypeKey] = type.ToString();
        return RedirectToAction("Index", "Cart");
    }
}
