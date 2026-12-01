using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shiny.Web.Models;

namespace Shiny.Web.Areas.Admin.Controllers;

// Contrôle serveur : un visiteur est redirigé vers la connexion, un Client reçoit "accès refusé" (TC22).
[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
public class DashboardController : Controller
{
    public IActionResult Index()
    {
        return View();
    }
}
