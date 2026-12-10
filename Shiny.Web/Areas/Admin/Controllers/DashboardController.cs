using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shiny.Web.Models;
using Shiny.Web.Services.Dashboard;
using Shiny.Web.Services.Pricing;

namespace Shiny.Web.Areas.Admin.Controllers;

// Contrôle serveur : un visiteur est redirigé vers la connexion, un Client reçoit "accès refusé" (TC22).
[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
public class DashboardController(IDashboardService dashboard, TimeProvider timeProvider) : Controller
{
    /// <param name="period">Raccourci : 7, 30, 90 ou year.</param>
    public async Task<IActionResult> Index(string? period, DateOnly? from, DateOnly? to, CancellationToken ct)
    {
        var today = PriceRules.Today(timeProvider.GetUtcNow());
        var (start, end) = DashboardRules.ResolvePeriod(period, from, to, today);

        var model = await dashboard.GetAsync(start, end, ct);
        model.Preset = from is null && to is null ? (period is "7" or "90" or "year" ? period : "30") : null;
        return View(model);
    }
}
