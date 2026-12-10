using Microsoft.AspNetCore.Mvc;
using Shiny.Web.Services.Contact;

namespace Shiny.Web.ViewComponents;

/// <summary>Nombre de messages « Nouveau » à côté de « Messages » dans le menu admin.</summary>
public class NewMessagesBadgeViewComponent(IContactAdminService messages) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
        => View(await messages.NewCountAsync(HttpContext.RequestAborted));
}
