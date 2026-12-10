using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shiny.Web.Models;
using Shiny.Web.Services.Pricing;
using Shiny.Web.ViewModels.Pricing;

namespace Shiny.Web.Areas.Admin.Controllers;

/// <summary>Soldes sur les produits (§ 7.1, 11.5). Réservé au rôle Admin (TC22).</summary>
[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
[AutoValidateAntiforgeryToken]
public class DiscountsController(IDiscountAdminService discounts, TimeProvider timeProvider) : Controller
{
    private const string FlashKey = "AccountMessage";

    public async Task<IActionResult> Index(string? q, string? state, int page = 1, CancellationToken ct = default)
        => View(await discounts.ListAsync(q, state, page, ct));

    [HttpGet]
    public async Task<IActionResult> Create(int? productId, CancellationToken ct)
    {
        var today = PriceRules.Today(timeProvider.GetUtcNow());
        var form = new DiscountFormViewModel
        {
            ProductId = productId ?? 0,
            StartDate = today,
            EndDate = today.AddDays(14),
            DiscountType = Models.Entities.PromoDiscountType.Percentage
        };
        return View(await WithProductsAsync(form, ct));
    }

    [HttpPost]
    public Task<IActionResult> Create(DiscountFormViewModel form, CancellationToken ct) => SaveAsync(0, form, ct);

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var discount = await discounts.GetAsync(id, ct);
        return discount is null ? NotFound() : View(await WithProductsAsync(DiscountFormViewModel.From(discount), ct));
    }

    [HttpPost]
    public Task<IActionResult> Edit(int id, DiscountFormViewModel form, CancellationToken ct) => SaveAsync(id, form, ct);

    [HttpPost]
    public async Task<IActionResult> SetActive(int id, bool isActive, string? returnUrl, CancellationToken ct)
    {
        if (!await discounts.SetActiveAsync(id, isActive, ct))
        {
            return NotFound();
        }

        TempData[FlashKey] = isActive ? "La solde a été activée." : "La solde a été désactivée.";
        return !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        if (!await discounts.DeleteAsync(id, ct))
        {
            return NotFound();
        }

        TempData[FlashKey] = "La solde a été supprimée.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> SaveAsync(int id, DiscountFormViewModel form, CancellationToken ct)
    {
        form.Id = id;
        if (!ModelState.IsValid)
        {
            return View(await WithProductsAsync(form, ct));
        }

        var result = await discounts.SaveAsync(id, form, ct);
        switch (result)
        {
            case DiscountSaveResult.NotFound:
                return NotFound();
            case DiscountSaveResult.Saved:
                TempData[FlashKey] = id == 0 ? "La solde a été créée." : "La solde a été modifiée.";
                return RedirectToAction(nameof(Index));
            default:
                ModelState.AddModelError(string.Empty, result switch
                {
                    DiscountSaveResult.ProductNotFound => "Ce produit n'existe plus.",
                    DiscountSaveResult.Overlap => "Ce produit a déjà une solde active sur ces dates. Modifiez ses dates ou désactivez l'autre solde.",
                    _ => "Cette réduction rendrait le prix nul : choisissez une valeur plus faible."
                });
                return View(await WithProductsAsync(form, ct));
        }
    }

    private async Task<DiscountFormViewModel> WithProductsAsync(DiscountFormViewModel form, CancellationToken ct)
    {
        form.Products = await discounts.ProductOptionsAsync(ct);
        form.ProductPrice = form.Products.FirstOrDefault(p => p.Id == form.ProductId)?.Price;
        return form;
    }
}
