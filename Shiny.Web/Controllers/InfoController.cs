using Microsoft.AspNetCore.Mvc;

namespace Shiny.Web.Controllers;

/// <summary>Pages d'information : livraison, conditions générales, confidentialité.</summary>
public class InfoController : Controller
{
    public IActionResult Delivery() => View();

    public IActionResult Terms() => View();

    public IActionResult Privacy() => View();
}
