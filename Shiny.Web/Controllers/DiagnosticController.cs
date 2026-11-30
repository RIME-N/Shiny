using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shiny.Web.Data;
using Shiny.Web.ViewModels;

namespace Shiny.Web.Controllers;

/// <summary>Page de vérification de la base, accessible en développement uniquement.</summary>
public class DiagnosticController(
    ApplicationDbContext db,
    IWebHostEnvironment environment,
    ILogger<DiagnosticController> logger) : Controller
{
    public async Task<IActionResult> Index()
    {
        if (!environment.IsDevelopment())
        {
            return NotFound();
        }

        var model = new DatabaseStatusViewModel();

        try
        {
            // Une requête réelle donne un message d'erreur plus utile que CanConnectAsync().
            model.Categories = await db.Categories
                .AsNoTracking()
                .OrderBy(c => c.Id)
                .Select(c => c.Name)
                .ToListAsync();
            model.ProductCount = await db.Products.CountAsync();
            model.CanConnect = true;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Échec de la vérification de la base de données.");
            model.ErrorMessage = ex.GetBaseException().Message;
        }

        return View(model);
    }
}
