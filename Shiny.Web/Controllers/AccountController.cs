using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Shiny.Web.Models.Entities;
using Shiny.Web.Services;
using Shiny.Web.ViewModels;

namespace Shiny.Web.Controllers;

[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public class AccountController(
    IAccountService accountService,
    SignInManager<ApplicationUser> signInManager,
    ILogger<AccountController> logger) : Controller
{
    [HttpGet, AllowAnonymous]
    public IActionResult Register(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToLocal(returnUrl);
        }

        ViewData["ReturnUrl"] = returnUrl;
        return View(new RegisterViewModel());
    }

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var (result, user) = await accountService.RegisterClientAsync(model);
        if (result.Succeeded && user is not null)
        {
            await signInManager.SignInAsync(user, isPersistent: false);
            logger.LogInformation("Nouveau compte client {UserId}.", user.Id);
            TempData["AccountMessage"] = "Votre compte a été créé. Bienvenue chez SHINY !";
            return RedirectToLocal(returnUrl);
        }

        AddErrors(result);
        return View(model);
    }

    [HttpGet, AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToLocal(returnUrl);
        }

        ViewData["ReturnUrl"] = returnUrl;
        return View(new LoginViewModel());
    }

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // Le nom d'utilisateur est l'adresse e-mail.
        var result = await signInManager.PasswordSignInAsync(
            model.Email.Trim(), model.Password, model.RememberMe, lockoutOnFailure: true);

        if (result.Succeeded)
        {
            return RedirectToLocal(returnUrl);
        }

        // Message identique pour une adresse inconnue, un mauvais mot de passe
        // ou un compte désactivé : on ne révèle pas quels comptes existent.
        ModelState.AddModelError(string.Empty, result.IsLockedOut
            ? "Trop de tentatives. Réessayez dans quelques minutes."
            : "Adresse e-mail ou mot de passe incorrect.");

        return View(model);
    }

    // POST uniquement : un simple lien ne doit pas pouvoir déconnecter l'utilisateur.
    [HttpPost, Authorize, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await signInManager.SignOutAsync();
        TempData["AccountMessage"] = "Vous êtes déconnecté(e).";
        return RedirectToAction("Index", "Home");
    }

    [HttpGet, AllowAnonymous]
    public IActionResult AccessDenied()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }

    private IActionResult RedirectToLocal(string? returnUrl)
        // Empêche une redirection vers un site extérieur.
        => Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction("Index", "Home");

    private void AddErrors(IdentityResult result)
    {
        var errors = result.Errors
            .Select(e => (
                Key: e.Code.StartsWith("Password") ? nameof(RegisterViewModel.Password)
                    : e.Code is "DuplicateEmail" or "DuplicateUserName" or "InvalidEmail" or "InvalidUserName"
                        ? nameof(RegisterViewModel.Email)
                        : string.Empty,
                e.Description))
            .Distinct();

        // Une ligne par champ : tous les critères manquants du mot de passe sont affichés ensemble.
        foreach (var group in errors.GroupBy(e => e.Key, e => e.Description))
        {
            ModelState.AddModelError(group.Key, string.Join(" ", group));
        }
    }
}
