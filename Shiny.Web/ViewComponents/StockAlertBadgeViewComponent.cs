using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shiny.Web.Data;

namespace Shiny.Web.ViewComponents;

/// <summary>Nombre de variantes actives en rupture ou en stock faible, affiché à côté de « Stocks » dans le menu admin (partie 8, lot B).</summary>
public class StockAlertBadgeViewComponent(ApplicationDbContext db) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        var count = await db.ProductVariants.CountAsync(v => v.IsActive && v.StockQuantity <= v.LowStockThreshold, HttpContext.RequestAborted);
        return View(count);
    }
}
