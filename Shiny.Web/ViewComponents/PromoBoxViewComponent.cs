using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Shiny.Web.Services.Promo;

namespace Shiny.Web.ViewComponents;

/// <summary>Zone « Code promo » du récapitulatif du panier.</summary>
public class PromoBoxViewComponent(IPromoCodeService promo) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync(decimal subtotal, decimal productDiscount, decimal? nonDiscounted = null)
    {
        var userId = UserClaimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier);
        var applied = userId is null ? null : await promo.GetAppliedAsync(userId, subtotal, productDiscount, nonDiscounted);
        return View(applied);
    }
}
