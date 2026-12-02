using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shiny.Web.Data;
using Shiny.Web.Models.Entities;
using Shiny.Web.ViewModels.Admin;

namespace Shiny.Web.Areas.Admin.Controllers;

public class CategoriesController : CatalogAdminControllerBase
{
    private readonly ApplicationDbContext _db;

    public CategoriesController(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var items = await _db.Categories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CategoryListItemViewModel
            {
                Id = c.Id,
                Name = c.Name,
                Description = c.Description,
                IsActive = c.IsActive,
                ProductCount = c.Products.Count
            })
            .ToListAsync();

        return View(items);
    }

    public IActionResult Create() => View(new CategoryFormViewModel());

    [HttpPost]
    public async Task<IActionResult> Create(CategoryFormViewModel model)
    {
        model.Name = model.Name?.Trim() ?? string.Empty;
        model.Description = NullIfBlank(model.Description);

        if (ModelState.IsValid && await _db.Categories.AnyAsync(c => c.Name == model.Name))
        {
            ModelState.AddModelError(nameof(model.Name), "Une catégorie porte déjà ce nom.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        _db.Categories.Add(new Category
        {
            Name = model.Name,
            Description = model.Description,
            IsActive = model.IsActive
        });

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(nameof(model.Name), "Une catégorie porte déjà ce nom.");
            return View(model);
        }

        Success($"Catégorie « {model.Name} » créée.");
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var category = await _db.Categories.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
        if (category is null)
        {
            return NotFound();
        }

        return View(new CategoryFormViewModel
        {
            Id = category.Id,
            Name = category.Name,
            Description = category.Description,
            IsActive = category.IsActive
        });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, CategoryFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var category = await _db.Categories.FirstOrDefaultAsync(c => c.Id == id);
        if (category is null)
        {
            return NotFound();
        }

        model.Name = model.Name?.Trim() ?? string.Empty;
        model.Description = NullIfBlank(model.Description);

        if (ModelState.IsValid && await _db.Categories.AnyAsync(c => c.Name == model.Name && c.Id != id))
        {
            ModelState.AddModelError(nameof(model.Name), "Une autre catégorie porte déjà ce nom.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        category.Name = model.Name;
        category.Description = model.Description;
        category.IsActive = model.IsActive;

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(nameof(model.Name), "Une autre catégorie porte déjà ce nom.");
            return View(model);
        }

        Success($"Catégorie « {category.Name} » modifiée.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> ToggleActive(int id)
    {
        var category = await _db.Categories.FindAsync(id);
        if (category is null)
        {
            return NotFound();
        }

        category.IsActive = !category.IsActive;
        await _db.SaveChangesAsync();

        Success(category.IsActive
            ? $"Catégorie « {category.Name} » activée."
            : $"Catégorie « {category.Name} » désactivée.");

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var category = await _db.Categories.FindAsync(id);
        if (category is null)
        {
            return NotFound();
        }

        // Règle du cahier des charges : une catégorie utilisée par des produits ne peut pas être supprimée.
        if (await _db.Products.AnyAsync(p => p.CategoryId == id))
        {
            Failure($"La catégorie « {category.Name} » contient des produits : désactivez-la, ou déplacez d'abord ses produits.");
            return RedirectToAction(nameof(Index));
        }

        _db.Categories.Remove(category);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            Failure($"La catégorie « {category.Name} » ne peut pas être supprimée. Désactivez-la à la place.");
            return RedirectToAction(nameof(Index));
        }

        Success($"Catégorie « {category.Name} » supprimée.");
        return RedirectToAction(nameof(Index));
    }
}
