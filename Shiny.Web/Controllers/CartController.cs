using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Shiny.Web.Models.Entities;
using Shiny.Web.Services.Carts;

namespace Shiny.Web.Controllers;

/// <summary>
/// Panier du client connecté (compte obligatoire, décision de l'équipe).
/// Le navigateur envoie seulement une variante, une ligne et une quantité : le reste est recalculé par <see cref="ICartService"/>.
/// </summary>
[Authorize]
[AutoValidateAntiforgeryToken]
public class CartController(ICartService cart, UserManager<ApplicationUser> userManager) : Controller
{
    public const string MessageKey = "CartMessage";
    public const string MessageTypeKey = "CartMessageType";

    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var userId = userManager.GetUserId(User);
        if (userId is null)
        {
            return Challenge();
        }

        return View(await cart.GetCartAsync(userId, ct));
    }

    /// <summary>
    /// Ajout depuis la fiche produit ou une carte produit.
    /// <paramref name="productId"/> et <paramref name="returnUrl"/> servent uniquement à revenir sur la bonne page.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Add(
        [FromForm(Name = "variant")] int variantId,
        int quantity = 1,
        int productId = 0,
        bool goToCart = false,
        string? returnUrl = null,
        CancellationToken ct = default)
    {
        var userId = userManager.GetUserId(User);
        if (userId is null)
        {
            return Challenge();
        }

        var result = ModelState.IsValid
            ? await cart.AddAsync(userId, variantId, quantity, ct)
            : CartResult.Fail("Quantité invalide : saisissez un nombre entier.");

        SetMessage(result);

        if (goToCart && result.Succeeded)
        {
            return RedirectToAction(nameof(Index));
        }

        // Ajout depuis une carte produit : on reste sur la page du catalogue (adresse locale uniquement).
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return LocalRedirect(returnUrl);
        }

        int? backTo = result.ProductId ?? (productId > 0 ? (int?)productId : null);
        if (backTo is null)
        {
            return RedirectToAction(nameof(Index));
        }

        return RedirectToAction("Details", "Catalog", new { area = "", id = backTo });
    }

    /// <summary>
    /// Un visiteur qui clique sur « Ajouter » est envoyé vers la connexion, qui le renvoie ici en GET :
    /// on l'emmène simplement vers son panier.
    /// </summary>
    [HttpGet]
    [ActionName(nameof(Add))]
    public IActionResult AddGet() => RedirectToAction(nameof(Index));

    [HttpPost]
    public async Task<IActionResult> Update(int itemId, int quantity, CancellationToken ct)
    {
        var userId = userManager.GetUserId(User);
        if (userId is null)
        {
            return Challenge();
        }

        var result = ModelState.IsValid
            ? await cart.UpdateQuantityAsync(userId, itemId, quantity, ct)
            : CartResult.Fail("Quantité invalide : saisissez un nombre entier.");

        SetMessage(result);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Remove(int itemId, CancellationToken ct)
    {
        var userId = userManager.GetUserId(User);
        if (userId is null)
        {
            return Challenge();
        }

        SetMessage(await cart.RemoveAsync(userId, itemId, ct));
        return RedirectToAction(nameof(Index));
    }

    private void SetMessage(CartResult result)
    {
        TempData[MessageKey] = result.Message;
        TempData[MessageTypeKey] = result.Type.ToString();
    }
}
