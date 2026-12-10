using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Shiny.Web.Services.Orders;

namespace Shiny.Web.ViewComponents;

/// <summary>Cloche du menu avec le nombre de notifications non lues (visible seulement une fois connecté).</summary>
public class NotificationBellViewComponent(INotificationService notifications) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        var userId = (User as ClaimsPrincipal)?.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null)
        {
            return Content(string.Empty);
        }

        return View(await notifications.UnreadCountAsync(userId, HttpContext.RequestAborted));
    }
}
