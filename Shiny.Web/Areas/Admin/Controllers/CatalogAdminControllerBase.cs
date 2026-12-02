using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shiny.Web.Models;

namespace Shiny.Web.Areas.Admin.Controllers;

/// <summary>
/// Base des contrôleurs d'administration du catalogue : réservés au rôle Admin,
/// avec vérification automatique du jeton anti-falsification (CSRF) sur tous les POST.
/// </summary>
[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
[AutoValidateAntiforgeryToken]
public abstract class CatalogAdminControllerBase : Controller
{
    protected void Success(string message) => TempData["AdminMessage"] = message;

    protected void Failure(string message) => TempData["AdminError"] = message;

    protected static string? NullIfBlank(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    /// <summary>Retourne à la page d'origine (si l'adresse est locale), sinon à l'action par défaut.</summary>
    protected IActionResult RedirectBack(string? returnUrl, string fallbackAction)
    {
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return LocalRedirect(returnUrl);
        }

        return RedirectToAction(fallbackAction);
    }
}
