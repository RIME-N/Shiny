using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Shiny.Web.Models;
using Shiny.Web.Models.Entities;
using Shiny.Web.ViewModels;

namespace Shiny.Web.Controllers;

// Chaque action ne travaille que sur l'utilisateur connecté (GetUserAsync(User)),
// jamais sur un identifiant envoyé par le navigateur.
[Authorize]
public class ProfileController(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager) : Controller
{
    public async Task<IActionResult> Index()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        return View(await ToViewModelAsync(user));
    }

    [HttpGet]
    public async Task<IActionResult> Edit()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        return View(await ToViewModelAsync(user));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(ProfileViewModel model)
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        var isClient = await userManager.IsInRoleAsync(user, Roles.Client);
        if (isClient)
        {
            // Mêmes champs obligatoires qu'à l'inscription. L'administrateur, lui, peut les laisser vides.
            RequireField(model.PhoneNumber, nameof(model.PhoneNumber), "Le numéro de téléphone est obligatoire.");
            RequireField(model.ProfileAddress, nameof(model.ProfileAddress), "L'adresse est obligatoire.");
            RequireField(model.City, nameof(model.City), "La ville est obligatoire.");
            RequireField(model.Region, nameof(model.Region), "Le gouvernorat est obligatoire.");
        }

        if (!ModelState.IsValid)
        {
            return View(Redisplay(model, user, isClient));
        }

        user.FirstName = model.FirstName.Trim();
        user.LastName = model.LastName.Trim();
        user.PhoneNumber = Clean(model.PhoneNumber);
        user.ProfileAddress = Clean(model.ProfileAddress);
        user.City = Clean(model.City);
        user.Region = Clean(model.Region);
        user.DateOfBirth = model.DateOfBirth;
        user.Gender = model.Gender;

        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
            return View(Redisplay(model, user, isClient));
        }

        // Le prénom affiché dans le menu est lu dans le cookie : on le régénère.
        await signInManager.RefreshSignInAsync(user);

        TempData["AccountMessage"] = "Votre profil a été mis à jour.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult ChangePassword()
    {
        return View(new ChangePasswordViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        // Identity vérifie l'ancien mot de passe et hache le nouveau : PasswordHash n'est jamais touché.
        // Les messages d'erreur sont déjà en français (FrenchIdentityErrorDescriber).
        var result = await userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
            return View(model);
        }

        await signInManager.RefreshSignInAsync(user);
        TempData["AccountMessage"] = "Votre mot de passe a été modifié.";
        return RedirectToAction(nameof(Index));
    }

    private void RequireField(string? value, string key, string message)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            ModelState.AddModelError(key, message);
        }
    }

    private static string? Clean(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    // Les champs en lecture seule ne sont pas postés : on les remet depuis la base.
    private static ProfileViewModel Redisplay(ProfileViewModel model, ApplicationUser user, bool isClient)
    {
        model.Email = user.Email ?? string.Empty;
        model.IsClient = isClient;
        return model;
    }

    private async Task<ProfileViewModel> ToViewModelAsync(ApplicationUser user) => new()
    {
        Email = user.Email ?? string.Empty,
        IsClient = await userManager.IsInRoleAsync(user, Roles.Client),
        FirstName = user.FirstName,
        LastName = user.LastName,
        PhoneNumber = user.PhoneNumber,
        ProfileAddress = user.ProfileAddress,
        City = user.City,
        Region = user.Region,
        DateOfBirth = user.DateOfBirth,
        Gender = user.Gender
    };
}
