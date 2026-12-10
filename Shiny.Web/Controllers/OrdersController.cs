using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shiny.Web.Models.Entities;
using Shiny.Web.Services.Orders;

namespace Shiny.Web.Controllers;

/// <summary>Commandes du client connecté (§ 9.2). Un client ne voit jamais la commande d'un autre (TC16).</summary>
[Authorize]
[AutoValidateAntiforgeryToken]
public class OrdersController(IOrderQueryService orders, IOrderStatusService status) : Controller
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet("Orders")]
    public async Task<IActionResult> Index(int page = 1, CancellationToken ct = default)
        => View(await orders.ListForUserAsync(UserId, page, ct));

    [HttpGet("Orders/{orderNumber}")]
    public async Task<IActionResult> Details(string orderNumber, CancellationToken ct)
    {
        var (order, exists) = await orders.GetForUserAsync(UserId, orderNumber, ct);
        if (order is not null)
        {
            return View(order);
        }

        // Numéro inconnu : 404. Commande d'un autre client : accès refusé (403), sans aucune donnée.
        return exists ? Forbid() : NotFound();
    }

    [HttpPost("Orders/{orderNumber}/Cancel")]
    public async Task<IActionResult> Cancel(string orderNumber, CancellationToken ct)
    {
        var result = await status.CancelByClientAsync(UserId, orderNumber, ct);

        switch (result)
        {
            case OrderChangeResult.Forbidden:
                return Forbid();
            case OrderChangeResult.NotFound:
                return NotFound();
            case OrderChangeResult.InvalidTransition:
                TempData["AccountMessage"] = "Cette commande ne peut plus être annulée : elle est déjà prise en charge. Contactez-nous si besoin.";
                break;
            default:
                TempData["AccountMessage"] = $"La commande {orderNumber.ToUpperInvariant()} a été annulée. Les articles sont remis en stock.";
                break;
        }

        return RedirectToAction(nameof(Details), new { orderNumber });
    }
}
