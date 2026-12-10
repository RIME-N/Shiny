using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shiny.Web.Services.Orders;

namespace Shiny.Web.Controllers;

[Authorize]
[AutoValidateAntiforgeryToken]
public class NotificationsController(INotificationService notifications) : Controller
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet]
    public async Task<IActionResult> Index(int page = 1, CancellationToken ct = default)
        => View(await notifications.ListAsync(UserId, page, ct));

    /// <summary>Ouvre une notification : elle est marquée lue, puis on va à la commande concernée.</summary>
    [HttpPost]
    public async Task<IActionResult> Open(int id, CancellationToken ct)
    {
        var orderNumber = await notifications.MarkReadAsync(UserId, id, ct);
        return orderNumber is null
            ? RedirectToAction(nameof(Index))
            : RedirectToAction("Details", "Orders", new { orderNumber });
    }

    [HttpPost]
    public async Task<IActionResult> MarkAllRead(CancellationToken ct)
    {
        await notifications.MarkAllReadAsync(UserId, ct);
        return RedirectToAction(nameof(Index));
    }
}
