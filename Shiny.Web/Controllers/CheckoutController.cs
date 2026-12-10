using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Shiny.Web.Models;
using Shiny.Web.Models.Entities;
using Shiny.Web.Services.Carts;
using Shiny.Web.Services.Orders;
using Shiny.Web.ViewModels.Orders;

namespace Shiny.Web.Controllers;

/// <summary>
/// Validation de commande (§ 8). Compte obligatoire. Le navigateur n'envoie que l'adresse et le mode de paiement :
/// produits, prix, réductions et total sont recalculés par le serveur.
/// </summary>
[Authorize]
[AutoValidateAntiforgeryToken]
public class CheckoutController(
    ICheckoutService checkout,
    ICartService cart,
    UserManager<ApplicationUser> userManager) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        var current = await cart.GetCartAsync(user.Id, ct);
        if (current.IsEmpty)
        {
            return RedirectWith(CartMessageType.Error, "Votre panier est vide.");
        }

        if (!current.CanCheckout)
        {
            return RedirectWith(CartMessageType.Error, "Corrigez les articles indisponibles avant de commander.");
        }

        // Préremplissage avec le profil : le client peut saisir une autre adresse (TC12).
        var form = new CheckoutFormViewModel
        {
            RecipientFirstName = user.FirstName,
            RecipientLastName = user.LastName,
            PhoneNumber = user.PhoneNumber ?? string.Empty,
            AddressLine = user.ProfileAddress ?? string.Empty,
            City = user.City ?? string.Empty,
            Region = user.Region ?? string.Empty
        };
        return View(new CheckoutPageViewModel { Form = form, Cart = current });
    }

    [HttpPost]
    public async Task<IActionResult> Index([Bind(Prefix = "Form")] CheckoutFormViewModel form, CancellationToken ct)
    {
        var userId = userManager.GetUserId(User);
        if (userId is null)
        {
            return Challenge();
        }

        if (!Governorates.All.Contains(form.Region ?? string.Empty))
        {
            ModelState.AddModelError("Form.Region", "Choisissez un gouvernorat dans la liste.");
        }

        if (!OrderRules.IsPaymentMethodAvailable(form.PaymentMethod))
        {
            ModelState.AddModelError("Form.PaymentMethod", "Ce mode de paiement n'est pas disponible. Choisissez le paiement à la livraison.");
        }

        if (!ModelState.IsValid)
        {
            return View(new CheckoutPageViewModel { Form = form, Cart = await cart.GetCartAsync(userId, ct) });
        }

        var result = await checkout.PlaceOrderAsync(userId, form, ct);
        if (result.Succeeded)
        {
            return RedirectToAction(nameof(Confirmation), new { orderNumber = result.OrderNumber });
        }

        if (result.Outcome is CheckoutOutcome.CartEmpty or CheckoutOutcome.CartHasIssues or CheckoutOutcome.StockChanged)
        {
            return RedirectWith(CartMessageType.Error, result.Message ?? "La commande n'a pas pu être validée.");
        }

        ModelState.AddModelError(string.Empty, result.Message ?? "La commande n'a pas pu être validée.");
        return View(new CheckoutPageViewModel { Form = form, Cart = await cart.GetCartAsync(userId, ct) });
    }

    [HttpGet]
    public async Task<IActionResult> Confirmation(string orderNumber, CancellationToken ct)
    {
        var userId = userManager.GetUserId(User);
        if (userId is null)
        {
            return Challenge();
        }

        var model = await checkout.GetConfirmationAsync(userId, orderNumber, ct);
        return model is null ? NotFound() : View(model);
    }

    private IActionResult RedirectWith(CartMessageType type, string message)
    {
        TempData[CartController.MessageKey] = message;
        TempData[CartController.MessageTypeKey] = type.ToString();
        return RedirectToAction("Index", "Cart");
    }
}
