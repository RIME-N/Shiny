using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shiny.Web.Models;
using Shiny.Web.Models.Entities;
using Shiny.Web.Services.Orders;

namespace Shiny.Web.Areas.Admin.Controllers;

/// <summary>Gestion des commandes (§ 9.4). Réservé au rôle Admin (TC22).</summary>
[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
[AutoValidateAntiforgeryToken]
public class OrdersController(IOrderQueryService orders, IOrderStatusService status) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(
        string? q, OrderStatus? status, DateOnly? from, DateOnly? to, int page = 1, CancellationToken ct = default)
        => View(await orders.ListForAdminAsync(q, status, from, to, page, ct));

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var order = await orders.GetForAdminAsync(id, ct);
        return order is null ? NotFound() : View(order);
    }

    [HttpPost]
    public async Task<IActionResult> ChangeStatus(int id, OrderStatus newStatus, CancellationToken ct)
    {
        var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var result = await status.ChangeByAdminAsync(id, newStatus, adminId, ct);

        switch (result)
        {
            case OrderChangeResult.NotFound:
                return NotFound();
            case OrderChangeResult.InvalidTransition:
                TempData["AccountMessage"] = "Ce changement de statut n'est pas possible (la commande a peut-être déjà été modifiée).";
                break;
            default:
                TempData["AccountMessage"] = $"Statut mis à jour : {OrderRules.Label(newStatus)}. Le client a été notifié.";
                break;
        }

        return RedirectToAction(nameof(Details), new { id });
    }
}
