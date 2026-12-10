using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shiny.Web.Models;
using Shiny.Web.Services.Reviews;

namespace Shiny.Web.Areas.Admin.Controllers;

/// <summary>Modération des avis (§ 10) : masquer ou rétablir. Réservé au rôle Admin (TC22).</summary>
[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
[AutoValidateAntiforgeryToken]
public class ReviewsController(IReviewService reviews) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(string? q, int? rating, string? state, int page = 1, CancellationToken ct = default)
        => View(await reviews.ListForAdminAsync(q, rating, state, page, ct));

    [HttpPost]
    public async Task<IActionResult> SetVisible(int id, bool visible, string? returnQuery, CancellationToken ct)
    {
        if (!await reviews.SetVisibleAsync(id, visible, ct))
        {
            return NotFound();
        }

        TempData["AccountMessage"] = visible ? "Avis rétabli." : "Avis masqué : il n'apparaît plus sur le site ni dans la moyenne.";
        return RedirectToAction(nameof(Index));
    }
}
