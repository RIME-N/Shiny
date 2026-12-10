using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shiny.Web.Models;
using Shiny.Web.Models.Entities;
using Shiny.Web.Services.Contact;
using Shiny.Web.ViewModels.Contact;

namespace Shiny.Web.Areas.Admin.Controllers;

/// <summary>Boîte de réception des messages de contact (§ 12). Réservé au rôle Admin (TC22).</summary>
[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
[AutoValidateAntiforgeryToken]
public class MessagesController(IContactAdminService messages) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(string? q, ContactStatus? status, int page = 1, CancellationToken ct = default)
        => View(await messages.ListAsync(q, status, page, ct));

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var message = await messages.GetAsync(id, ct);
        return message is null ? NotFound() : View(message);
    }

    [HttpPost]
    public async Task<IActionResult> SetStatus(int id, ContactStatus status, CancellationToken ct)
    {
        if (!await messages.SetStatusAsync(id, status, ct))
        {
            return NotFound();
        }

        TempData["AccountMessage"] = $"Message marqué « {ContactLabels.Label(status)} ».";
        return RedirectToAction(nameof(Details), new { id });
    }
}
