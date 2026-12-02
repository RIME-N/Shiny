using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Shiny.Web.Models.Entities;
using Shiny.Web.Services.Contact;
using Shiny.Web.ViewModels;

namespace Shiny.Web.Controllers;

public class ContactController(
    IContactService contacts,
    ContactSpamGuard spamGuard,
    TimeProvider clock,
    ILogger<ContactController> logger) : Controller
{
    private const int MaxMessagesPerHour = 3;

    [HttpGet]
    public IActionResult Index()
    {
        var model = new ContactViewModel { FormToken = spamGuard.CreateToken() };

        // Un client connecté retrouve son nom et son e-mail déjà remplis.
        if (User.Identity?.IsAuthenticated == true)
        {
            var first = User.FindFirstValue(ClaimTypes.GivenName);
            var last = User.FindFirstValue(ClaimTypes.Surname);
            model.Name = $"{first} {last}".Trim();
            model.Email = User.FindFirstValue(ClaimTypes.Email) ?? string.Empty;
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(ContactViewModel model, CancellationToken ct)
    {
        // Piège à robots : ce champ est caché, un humain ne le remplit pas. On fait comme si tout allait bien.
        if (!string.IsNullOrWhiteSpace(model.Website))
        {
            logger.LogWarning("Message de contact ignoré (champ piège rempli).");
            TempData["ContactSent"] = true;
            return RedirectToAction(nameof(Index));
        }

        switch (spamGuard.Validate(model.FormToken))
        {
            case FormTokenResult.TooFast:
                ModelState.AddModelError(string.Empty, "Envoi trop rapide. Patientez quelques secondes puis réessayez.");
                break;
            case FormTokenResult.Expired:
                ModelState.AddModelError(string.Empty, "Le formulaire a expiré. Vérifiez votre message puis renvoyez-le.");
                break;
            case FormTokenResult.Invalid:
                ModelState.AddModelError(string.Empty, "Formulaire invalide. Rechargez la page puis réessayez.");
                break;
        }

        var email = model.Email?.Trim().ToLowerInvariant() ?? string.Empty;

        if (ModelState.IsValid)
        {
            var since = clock.GetUtcNow().UtcDateTime.AddHours(-1);
            if (await contacts.CountRecentAsync(email, since, ct) >= MaxMessagesPerHour)
            {
                ModelState.AddModelError(string.Empty, "Vous avez déjà envoyé plusieurs messages récemment. Réessayez plus tard.");
            }
        }

        if (!ModelState.IsValid)
        {
            model.FormToken = spamGuard.CreateToken();   // nouveau jeton pour pouvoir renvoyer
            return View(model);
        }

        var message = new ContactMessage
        {
            UserId = User.Identity?.IsAuthenticated == true ? User.FindFirstValue(ClaimTypes.NameIdentifier) : null,
            Name = model.Name.Trim(),
            Email = email,
            PhoneNumber = string.IsNullOrWhiteSpace(model.PhoneNumber) ? null : model.PhoneNumber.Trim(),
            Subject = model.Subject.Trim(),
            Message = model.Message.Trim()
        };

        try
        {
            await contacts.SaveAsync(message, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Enregistrement du message de contact impossible.");
            model.FormToken = spamGuard.CreateToken();
            ModelState.AddModelError(string.Empty, "Votre message n'a pas pu être enregistré. Réessayez dans quelques instants.");
            return View(model);
        }

        TempData["ContactSent"] = true;
        return RedirectToAction(nameof(Index));
    }
}
