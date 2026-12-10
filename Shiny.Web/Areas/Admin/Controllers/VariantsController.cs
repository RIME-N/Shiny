using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shiny.Web.Data;
using Shiny.Web.Models.Entities;
using System.Security.Claims;
using Shiny.Web.Services;
using Shiny.Web.Services.Stock;
using Shiny.Web.ViewModels.Admin;

namespace Shiny.Web.Areas.Admin.Controllers;

public class VariantsController : CatalogAdminControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly IImageStorageService _images;
    private readonly IStockMovementRecorder _movements;

    public VariantsController(ApplicationDbContext db, IImageStorageService images, IStockMovementRecorder movements)
    {
        _db = db;
        _images = images;
        _movements = movements;
    }

    public async Task<IActionResult> Create(int productId)
    {
        var product = await _db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == productId);
        if (product is null)
        {
            return NotFound();
        }

        return View(new VariantFormViewModel
        {
            ProductId = product.Id,
            ProductName = product.Name,
            ProductBasePrice = product.BasePrice
        });
    }

    [HttpPost]
    public async Task<IActionResult> Create(VariantFormViewModel model)
    {
        var product = await _db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == model.ProductId);
        if (product is null)
        {
            return NotFound();
        }

        model.ProductName = product.Name;
        model.ProductBasePrice = product.BasePrice;

        Normalize(model);
        await ValidateAsync(model);

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        string? imageUrl = null;

        try
        {
            if (model.Image is { Length: > 0 })
            {
                imageUrl = await _images.SaveAsync(model.Image);
            }

            var created = new ProductVariant
            {
                ProductId = product.Id,
                VariantName = model.VariantName,
                ColorName = model.ColorName,
                ColorCode = model.ColorCode,
                Sku = model.Sku,
                VariantPrice = model.VariantPrice,
                StockQuantity = model.StockQuantity,
                LowStockThreshold = model.LowStockThreshold,
                IsActive = model.IsActive,
                ImageUrl = imageUrl
            };
            _db.ProductVariants.Add(created);
            await _db.SaveChangesAsync();

            // Journal des stocks (partie 8, lot B) : le stock de départ, une fois l'identifiant connu.
            if (created.StockQuantity > 0)
            {
                _movements.Record(created.Id, created.StockQuantity, StockMovementReason.InitialStock,
                    userId: User.FindFirstValue(ClaimTypes.NameIdentifier), note: "Stock initial");
                await _db.SaveChangesAsync();
            }
        }
        catch (DbUpdateException)
        {
            _images.Delete(imageUrl);
            ModelState.AddModelError(string.Empty, "Enregistrement impossible (SKU déjà utilisé ?). Réessayez.");
            return View(model);
        }

        Success($"Variante « {model.VariantName} » ajoutée.");
        return RedirectToAction("Details", "Products", new { id = product.Id });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var variant = await _db.ProductVariants
            .AsNoTracking()
            .Include(v => v.Product)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (variant is null || variant.Product is null)
        {
            return NotFound();
        }

        return View(new VariantFormViewModel
        {
            Id = variant.Id,
            ProductId = variant.ProductId,
            ProductName = variant.Product.Name,
            ProductBasePrice = variant.Product.BasePrice,
            VariantName = variant.VariantName,
            ColorName = variant.ColorName,
            ColorCode = variant.ColorCode,
            Sku = variant.Sku,
            VariantPrice = variant.VariantPrice,
            StockQuantity = variant.StockQuantity,
            LowStockThreshold = variant.LowStockThreshold,
            IsActive = variant.IsActive,
            ImageUrl = variant.ImageUrl
        });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, VariantFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var variant = await _db.ProductVariants
            .Include(v => v.Product)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (variant is null || variant.Product is null)
        {
            return NotFound();
        }

        // Le produit parent ne peut pas être changé depuis le formulaire.
        model.ProductId = variant.ProductId;
        model.ProductName = variant.Product.Name;
        model.ProductBasePrice = variant.Product.BasePrice;

        Normalize(model);
        await ValidateAsync(model);

        if (!ModelState.IsValid)
        {
            model.ImageUrl = variant.ImageUrl;
            return View(model);
        }

        variant.VariantName = model.VariantName;
        variant.ColorName = model.ColorName;
        variant.ColorCode = model.ColorCode;
        variant.Sku = model.Sku;
        variant.VariantPrice = model.VariantPrice;
        var stockBefore = variant.StockQuantity;
        variant.StockQuantity = model.StockQuantity;
        variant.LowStockThreshold = model.LowStockThreshold;
        variant.IsActive = model.IsActive;
        _movements.Record(variant.Id, model.StockQuantity - stockBefore, StockMovementReason.ManualAdjustment,
            userId: User.FindFirstValue(ClaimTypes.NameIdentifier), note: $"Stock {stockBefore} → {model.StockQuantity}");

        string? newUrl = null;
        string? oldUrl = null;

        try
        {
            if (model.Image is { Length: > 0 })
            {
                newUrl = await _images.SaveAsync(model.Image);
                oldUrl = variant.ImageUrl;
                variant.ImageUrl = newUrl;
            }
            else if (model.RemoveImage && variant.ImageUrl is not null)
            {
                oldUrl = variant.ImageUrl;
                variant.ImageUrl = null;
            }

            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            _images.Delete(newUrl);
            ModelState.AddModelError(string.Empty, "Enregistrement impossible (SKU déjà utilisé ?). Réessayez.");
            model.ImageUrl = oldUrl ?? variant.ImageUrl;
            return View(model);
        }

        _images.Delete(oldUrl);

        Success($"Variante « {variant.VariantName} » modifiée.");
        return RedirectToAction("Details", "Products", new { id = variant.ProductId });
    }

    [HttpPost]
    public async Task<IActionResult> ToggleActive(int id)
    {
        var variant = await _db.ProductVariants.FindAsync(id);
        if (variant is null)
        {
            return NotFound();
        }

        variant.IsActive = !variant.IsActive;
        await _db.SaveChangesAsync();

        Success(variant.IsActive
            ? $"Variante « {variant.VariantName} » activée."
            : $"Variante « {variant.VariantName} » désactivée.");

        return RedirectToAction("Details", "Products", new { id = variant.ProductId });
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var variant = await _db.ProductVariants.FirstOrDefaultAsync(v => v.Id == id);
        if (variant is null)
        {
            return NotFound();
        }

        var productId = variant.ProductId;

        if (await _db.ProductVariants.CountAsync(v => v.ProductId == productId) <= 1)
        {
            Failure("Un produit doit conserver au moins une variante. Désactivez le produit pour le retirer du catalogue.");
            return RedirectToAction("Details", "Products", new { id = productId });
        }

        var name = variant.VariantName;
        var imageUrl = variant.ImageUrl;

        _db.ProductVariants.Remove(variant);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            Failure($"La variante « {name} » est utilisée (commandes ou autres données). Désactivez-la à la place.");
            return RedirectToAction("Details", "Products", new { id = productId });
        }

        _images.Delete(imageUrl);

        Success($"Variante « {name} » supprimée.");
        return RedirectToAction("Details", "Products", new { id = productId });
    }

    // ---------------------------------------------------------------- Outils

    private static void Normalize(VariantFormViewModel model)
    {
        model.VariantName = model.VariantName?.Trim() ?? string.Empty;
        model.ColorName = NullIfBlank(model.ColorName);
        model.ColorCode = NullIfBlank(model.ColorCode)?.ToUpperInvariant();
        model.Sku = (model.Sku?.Trim() ?? string.Empty).ToUpperInvariant();
    }

    private async Task ValidateAsync(VariantFormViewModel model)
    {
        if (model.VariantPrice is decimal price && decimal.Round(price, 3) != price)
        {
            ModelState.AddModelError(nameof(model.VariantPrice), "Le prix ne peut pas avoir plus de 3 décimales.");
        }

        if (!string.IsNullOrEmpty(model.Sku)
            && await _db.ProductVariants.AnyAsync(v => v.Sku == model.Sku && v.Id != model.Id))
        {
            ModelState.AddModelError(nameof(model.Sku), "Ce SKU est déjà utilisé par une autre variante.");
        }

        if (model.Image is { Length: > 0 })
        {
            var error = await _images.ValidateAsync(model.Image);
            if (error is not null)
            {
                ModelState.AddModelError(nameof(model.Image), error);
            }
        }
    }
}
