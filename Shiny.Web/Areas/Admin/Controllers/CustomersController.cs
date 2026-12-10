using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shiny.Web.Models;
using Shiny.Web.Services.Customers;

namespace Shiny.Web.Areas.Admin.Controllers;

/// <summary>Gestion des clients (§ 11.7) : liste, fiche avec historique, activation / désactivation. Réservé au rôle Admin (TC22).</summary>
[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
[AutoValidateAntiforgeryToken]
public class CustomersController(ICustomerAdminService customers) : Controller
{
    private string AdminId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? state, int page = 1, CancellationToken ct = default)
        => View(await customers.ListAsync(q, state, page, ct));

    [HttpGet]
    public async Task<IActionResult> Details(string id, CancellationToken ct)
    {
        var customer = await customers.GetAsync(id, AdminId, ct);
        return customer is null ? NotFound() : View(customer);
    }

    [HttpPost]
    public async Task<IActionResult> SetActive(string id, bool active, CancellationToken ct)
    {
        var result = await customers.SetActiveAsync(id, active, AdminId, ct);

        switch (result)
        {
            case CustomerChangeResult.NotFound:
                return NotFound();
            case CustomerChangeResult.NotAllowed:
                TempData["AccountMessage"] = "Vous ne pouvez pas désactiver votre propre compte.";
                break;
            default:
                TempData["AccountMessage"] = active
                    ? "Compte réactivé : la cliente peut de nouveau se connecter."
                    : "Compte désactivé : la cliente ne peut plus se connecter. Ses commandes sont conservées.";
                break;
        }

        return RedirectToAction(nameof(Details), new { id });
    }
}
