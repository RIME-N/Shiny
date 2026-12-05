using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shiny.Web.Models;
using Shiny.Web.Services.Promo;
using Shiny.Web.ViewModels.Promo;

namespace Shiny.Web.Areas.Admin.Controllers;

/// <summary>Codes promo : liste, création, modification, activation, suppression. Réservé au rôle Admin (TC22).</summary>
[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
[AutoValidateAntiforgeryToken]
public class PromoCodesController(IPromoCodeAdminService promoAdmin, TimeProvider timeProvider) : Controller
{
    private const string FlashKey = "AccountMessage";   // affiché par _AdminLayout

    public async Task<IActionResult> Index(string? q, string? state, int page = 1, CancellationToken ct = default)
        => View(await promoAdmin.ListAsync(q, state, page, ct));

    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var code = await promoAdmin.GetAsync(id, ct);
        if (code is null)
        {
            return NotFound();
        }

        ViewData["Status"] = PromoRules.StatusOf(code, PromoRules.Today(timeProvider.GetUtcNow()));
        return View(code);
    }

    [HttpGet]
    public IActionResult Create()
    {
        var today = PromoRules.Today(timeProvider.GetUtcNow());
        return View(new PromoCodeFormViewModel { StartDate = today, EndDate = today.AddMonths(1) });
    }

    [HttpPost]
    public async Task<IActionResult> Create(PromoCodeFormViewModel form, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            return View(form);
        }

        if (!await promoAdmin.CreateAsync(form, ct))
        {
            ModelState.AddModelError(nameof(form.Code), "Ce code existe déjà.");
            return View(form);
        }

        TempData[FlashKey] = $"Le code {PromoRules.Normalize(form.Code)} a été créé.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var code = await promoAdmin.GetAsync(id, ct);
        return code is null ? NotFound() : View(PromoCodeFormViewModel.From(code));
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, PromoCodeFormViewModel form, CancellationToken ct)
    {
        form.Id = id;
        if (!ModelState.IsValid)
        {
            return View(form);
        }

        var result = await promoAdmin.UpdateAsync(id, form, ct);
        if (result is null)
        {
            return NotFound();
        }

        if (result == false)
        {
            ModelState.AddModelError(nameof(form.Code), "Un autre code porte déjà ce nom.");
            return View(form);
        }

        TempData[FlashKey] = $"Le code {PromoRules.Normalize(form.Code)} a été modifié.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> SetActive(int id, bool isActive, string? returnUrl, CancellationToken ct)
    {
        if (!await promoAdmin.SetActiveAsync(id, isActive, ct))
        {
            return NotFound();
        }

        TempData[FlashKey] = isActive ? "Le code a été activé." : "Le code a été désactivé.";
        return !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        switch (await promoAdmin.DeleteAsync(id, ct))
        {
            case PromoDeleteResult.NotFound:
                return NotFound();
            case PromoDeleteResult.HasUsages:
                TempData[FlashKey] = "Ce code a déjà été utilisé : désactivez-le plutôt que de le supprimer, pour garder l'historique des commandes.";
                return RedirectToAction(nameof(Details), new { id });
            default:
                TempData[FlashKey] = "Le code a été supprimé.";
                return RedirectToAction(nameof(Index));
        }
    }
}
