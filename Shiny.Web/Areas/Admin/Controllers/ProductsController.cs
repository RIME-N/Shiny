using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Shiny.Web.Data;
using Shiny.Web.Models.Entities;
using Shiny.Web.Services;
using Shiny.Web.ViewModels.Admin;

namespace Shiny.Web.Areas.Admin.Controllers;

public class ProductsController : CatalogAdminControllerBase
{
    private const int PageSize = 10;
    private const int MaxImagesPerProduct = 8;

    private readonly ApplicationDbContext _db;
    private readonly IImageStorageService _images;
    private readonly Shiny.Web.Services.Stock.IStockMovementRecorder _movements;

    public ProductsController(ApplicationDbContext db, IImageStorageService images, Shiny.Web.Services.Stock.IStockMovementRecorder movements)
    {
        _db = db;
        _images = images;
        _movements = movements;
    }

    // ------------------------------------------------------------------ Liste

    public async Task<IActionResult> Index([FromQuery] ProductListQuery query)
    {
        var search = query.Search?.Trim();
        var status = query.Status is "active" or "inactive" ? query.Status : "all";

        var products = _db.Products.AsNoTracking();

        if (!string.IsNullOrEmpty(search))
        {
            products = products.Where(p => p.Name.Contains(search) || p.Variants.Any(v => v.Sku.Contains(search)));
        }

        if (query.CategoryId is int categoryId)
        {
            products = products.Where(p => p.CategoryId == categoryId);
        }

        products = status switch
        {
            "active" => products.Where(p => p.IsActive),
            "inactive" => products.Where(p => !p.IsActive),
            _ => products
        };

        var total = await products.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        var page = Math.Clamp(query.Page, 1, totalPages);

        var items = await products
            .OrderByDescending(p => p.CreatedAt)
            .ThenByDescending(p => p.Id)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .Select(p => new ProductListItemViewModel
            {
                Id = p.Id,
                Name = p.Name,
                CategoryName = p.Category!.Name,
                BasePrice = p.BasePrice,
                IsActive = p.IsActive,
                MainImageUrl = p.MainImageUrl,
                VariantCount = p.Variants.Count,
                ActiveVariantCount = p.Variants.Count(v => v.IsActive),
                TotalStock = p.Variants.Sum(v => (int?)v.StockQuantity) ?? 0
            })
            .ToListAsync();

        var model = new ProductListViewModel
        {
            Search = search,
            CategoryId = query.CategoryId,
            Status = status,
            Result = new AdminPagedResult<ProductListItemViewModel>
            {
                Items = items,
                Page = page,
                PageSize = PageSize,
                TotalCount = total
            },
            Categories = await _db.Categories
                .AsNoTracking()
                .OrderBy(c => c.Name)
                .Select(c => new CategoryOptionViewModel { Id = c.Id, Name = c.Name })
                .ToListAsync()
        };

        return View(model);
    }

    // ----------------------------------------------------------------- Détail

    public async Task<IActionResult> Details(int id)
    {
        var product = await _db.Products
            .AsNoTracking()
            .AsSplitQuery()
            .Include(p => p.Category)
            .Include(p => p.Variants)
            .Include(p => p.Images)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (product is null)
        {
            return NotFound();
        }

        var model = new ProductDetailsViewModel
        {
            Id = product.Id,
            Name = product.Name,
            ShortDescription = product.ShortDescription,
            Description = product.Description,
            CategoryName = product.Category?.Name ?? string.Empty,
            BasePrice = product.BasePrice,
            IsActive = product.IsActive,
            MainImageUrl = product.MainImageUrl,
            CreatedAt = product.CreatedAt,
            UpdatedAt = product.UpdatedAt,
            MaxImages = MaxImagesPerProduct,
            Variants = product.Variants
                .OrderBy(v => v.Id)
                .Select(v => new ProductVariantRowViewModel
                {
                    Id = v.Id,
                    VariantName = v.VariantName,
                    ColorName = v.ColorName,
                    ColorCode = v.ColorCode,
                    Sku = v.Sku,
                    EffectivePrice = v.VariantPrice ?? product.BasePrice,
                    HasOwnPrice = v.VariantPrice is not null,
                    StockQuantity = v.StockQuantity,
                    LowStockThreshold = v.LowStockThreshold,
                    IsActive = v.IsActive,
                    ImageUrl = v.ImageUrl
                })
                .ToList(),
            Images = product.Images
                .OrderBy(i => i.DisplayOrder)
                .ThenBy(i => i.Id)
                .Select(i => new ProductImageRowViewModel
                {
                    Id = i.Id,
                    ImageUrl = i.ImageUrl,
                    IsPrimary = i.IsPrimary
                })
                .ToList()
        };

        return View(model);
    }

    // --------------------------------------------------------------- Création

    public async Task<IActionResult> Create()
    {
        var model = new ProductCreateViewModel();
        await FillCategoriesAsync(model, null);
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Create(ProductCreateViewModel model)
    {
        Normalize(model);
        model.DefaultVariantName = model.DefaultVariantName?.Trim() ?? string.Empty;
        model.DefaultVariantSku = (model.DefaultVariantSku?.Trim() ?? string.Empty).ToUpperInvariant();

        await ValidateProductAsync(model, null);

        if (!string.IsNullOrEmpty(model.DefaultVariantSku)
            && await _db.ProductVariants.AnyAsync(v => v.Sku == model.DefaultVariantSku))
        {
            ModelState.AddModelError(nameof(model.DefaultVariantSku), "Ce SKU est déjà utilisé par une autre variante.");
        }

        if (!ModelState.IsValid)
        {
            await FillCategoriesAsync(model, null);
            return View(model);
        }

        string? imageUrl = null;

        try
        {
            var product = new Product
            {
                Name = model.Name,
                ShortDescription = model.ShortDescription,
                Description = model.Description,
                BasePrice = model.BasePrice,
                CategoryId = model.CategoryId,
                IsActive = model.IsActive,
                Variants =
                {
                    new ProductVariant
                    {
                        VariantName = model.DefaultVariantName,
                        Sku = model.DefaultVariantSku,
                        StockQuantity = model.DefaultStockQuantity,
                        LowStockThreshold = model.DefaultLowStockThreshold,
                        IsActive = true
                    }
                }
            };

            if (model.MainImage is { Length: > 0 })
            {
                imageUrl = await _images.SaveAsync(model.MainImage);
                product.MainImageUrl = imageUrl;
                product.Images.Add(new ProductImage { ImageUrl = imageUrl, IsPrimary = true, DisplayOrder = 0 });
            }

            _db.Products.Add(product);
            await _db.SaveChangesAsync();

            // Journal des stocks (partie 8, lot B) : stock de départ de la variante par défaut.
            var firstVariant = product.Variants.First();
            if (firstVariant.StockQuantity > 0)
            {
                _movements.Record(firstVariant.Id, firstVariant.StockQuantity, StockMovementReason.InitialStock,
                    userId: User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, note: "Stock initial");
                await _db.SaveChangesAsync();
            }

            Success($"Produit « {product.Name} » créé. Vous pouvez maintenant ajouter des variantes et des images.");
            return RedirectToAction(nameof(Details), new { id = product.Id });
        }
        catch (DbUpdateException)
        {
            _images.Delete(imageUrl);
            ModelState.AddModelError(string.Empty, "Enregistrement impossible (SKU déjà utilisé ou donnée invalide). Réessayez.");
            await FillCategoriesAsync(model, null);
            return View(model);
        }
    }

    // ----------------------------------------------------------- Modification

    public async Task<IActionResult> Edit(int id)
    {
        var product = await _db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
        if (product is null)
        {
            return NotFound();
        }

        var model = new ProductFormViewModel
        {
            Id = product.Id,
            Name = product.Name,
            ShortDescription = product.ShortDescription,
            Description = product.Description,
            BasePrice = product.BasePrice,
            CategoryId = product.CategoryId,
            IsActive = product.IsActive,
            MainImageUrl = product.MainImageUrl
        };

        await FillCategoriesAsync(model, product.CategoryId);
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, ProductFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var product = await _db.Products.Include(p => p.Images).FirstOrDefaultAsync(p => p.Id == id);
        if (product is null)
        {
            return NotFound();
        }

        Normalize(model);
        await ValidateProductAsync(model, product.CategoryId);

        if (!ModelState.IsValid)
        {
            model.MainImageUrl = product.MainImageUrl;
            await FillCategoriesAsync(model, product.CategoryId);
            return View(model);
        }

        product.Name = model.Name;
        product.ShortDescription = model.ShortDescription;
        product.Description = model.Description;
        product.BasePrice = model.BasePrice;
        product.CategoryId = model.CategoryId;
        product.IsActive = model.IsActive;
        product.UpdatedAt = DateTime.UtcNow;

        string? newUrl = null;
        string? oldUrl = null;

        try
        {
            if (model.MainImage is { Length: > 0 })
            {
                newUrl = await _images.SaveAsync(model.MainImage);
                oldUrl = ReplacePrimaryImage(product, newUrl);
            }

            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            _images.Delete(newUrl);
            ModelState.AddModelError(string.Empty, "Enregistrement impossible. Réessayez.");
            model.MainImageUrl = product.MainImageUrl;
            await FillCategoriesAsync(model, product.CategoryId);
            return View(model);
        }

        _images.Delete(oldUrl);

        Success($"Produit « {product.Name} » modifié.");
        return RedirectToAction(nameof(Details), new { id = product.Id });
    }

    // ------------------------------------------------- Activation / suppression

    [HttpPost]
    public async Task<IActionResult> ToggleActive(int id, string? returnUrl)
    {
        var product = await _db.Products.FindAsync(id);
        if (product is null)
        {
            return NotFound();
        }

        product.IsActive = !product.IsActive;
        product.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        Success(product.IsActive
            ? $"« {product.Name} » est de nouveau actif."
            : $"« {product.Name} » est désactivé : il n'apparaît plus au catalogue.");

        return RedirectBack(returnUrl, nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var product = await _db.Products
            .Include(p => p.Images)
            .Include(p => p.Variants)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (product is null)
        {
            return NotFound();
        }

        var files = product.Images.Select(i => i.ImageUrl)
            .Append(product.MainImageUrl)
            .Concat(product.Variants.Select(v => v.ImageUrl))
            .Where(url => !string.IsNullOrEmpty(url))
            .Distinct()
            .ToList();

        var name = product.Name;
        _db.Products.Remove(product);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Produit référencé ailleurs (par exemple dans des commandes) : on conserve l'historique.
            Failure($"« {name} » est utilisé (commandes ou autres données) et ne peut pas être supprimé. Désactivez-le à la place.");
            return RedirectToAction(nameof(Details), new { id });
        }

        foreach (var url in files)
        {
            _images.Delete(url);
        }

        Success($"Produit « {name} » supprimé.");
        return RedirectToAction(nameof(Index));
    }

    // ------------------------------------------------------- Galerie d'images

    [HttpPost]
    public async Task<IActionResult> UploadImages(int id, List<IFormFile> files)
    {
        var product = await _db.Products.Include(p => p.Images).FirstOrDefaultAsync(p => p.Id == id);
        if (product is null)
        {
            return NotFound();
        }

        var uploads = files.Where(f => f.Length > 0).ToList();

        if (uploads.Count == 0)
        {
            Failure("Sélectionnez au moins une image.");
            return RedirectToAction(nameof(Details), new { id });
        }

        if (product.Images.Count + uploads.Count > MaxImagesPerProduct)
        {
            Failure($"Un produit peut avoir au maximum {MaxImagesPerProduct} images.");
            return RedirectToAction(nameof(Details), new { id });
        }

        // Toutes les images sont contrôlées avant d'écrire le premier fichier.
        foreach (var file in uploads)
        {
            var error = await _images.ValidateAsync(file);
            if (error is not null)
            {
                Failure($"« {Path.GetFileName(file.FileName)} » : {error}");
                return RedirectToAction(nameof(Details), new { id });
            }
        }

        var saved = new List<string>();

        try
        {
            var order = product.Images.Count == 0 ? 0 : product.Images.Max(i => i.DisplayOrder) + 1;

            foreach (var file in uploads)
            {
                var url = await _images.SaveAsync(file);
                saved.Add(url);

                var hasPrimary = product.Images.Any(i => i.IsPrimary);
                product.Images.Add(new ProductImage
                {
                    ImageUrl = url,
                    DisplayOrder = order++,
                    IsPrimary = !hasPrimary
                });

                if (!hasPrimary)
                {
                    product.MainImageUrl = url;
                }
            }

            product.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            foreach (var url in saved)
            {
                _images.Delete(url);
            }

            Failure("Impossible d'enregistrer les images. Réessayez.");
            return RedirectToAction(nameof(Details), new { id });
        }

        Success(uploads.Count == 1 ? "Image ajoutée." : $"{uploads.Count} images ajoutées.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> SetPrimaryImage(int id, int imageId)
    {
        var product = await _db.Products.Include(p => p.Images).FirstOrDefaultAsync(p => p.Id == id);
        var image = product?.Images.FirstOrDefault(i => i.Id == imageId);
        if (product is null || image is null)
        {
            return NotFound();
        }

        foreach (var item in product.Images)
        {
            item.IsPrimary = item.Id == imageId;
        }

        product.MainImageUrl = image.ImageUrl;
        product.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        Success("Image principale mise à jour.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> DeleteImage(int id, int imageId)
    {
        var product = await _db.Products.Include(p => p.Images).FirstOrDefaultAsync(p => p.Id == id);
        var image = product?.Images.FirstOrDefault(i => i.Id == imageId);
        if (product is null || image is null)
        {
            return NotFound();
        }

        var url = image.ImageUrl;
        var wasPrimary = image.IsPrimary;

        _db.ProductImages.Remove(image);

        if (wasPrimary)
        {
            var next = product.Images
                .Where(i => i.Id != imageId)
                .OrderBy(i => i.DisplayOrder)
                .ThenBy(i => i.Id)
                .FirstOrDefault();

            if (next is not null)
            {
                next.IsPrimary = true;
                product.MainImageUrl = next.ImageUrl;
            }
            else
            {
                product.MainImageUrl = null;
            }
        }

        product.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        _images.Delete(url);

        Success("Image supprimée.");
        return RedirectToAction(nameof(Details), new { id });
    }

    // ---------------------------------------------------------------- Outils

    private static void Normalize(ProductFormViewModel model)
    {
        model.Name = model.Name?.Trim() ?? string.Empty;
        model.ShortDescription = NullIfBlank(model.ShortDescription);
        model.Description = model.Description?.Trim() ?? string.Empty;
    }

    private async Task ValidateProductAsync(ProductFormViewModel model, int? currentCategoryId)
    {
        if (decimal.Round(model.BasePrice, 3) != model.BasePrice)
        {
            ModelState.AddModelError(nameof(model.BasePrice), "Le prix ne peut pas avoir plus de 3 décimales.");
        }

        if (model.CategoryId > 0
            && !await _db.Categories.AnyAsync(c => c.Id == model.CategoryId && (c.IsActive || c.Id == currentCategoryId)))
        {
            ModelState.AddModelError(nameof(model.CategoryId), "Cette catégorie n'existe pas ou est désactivée.");
        }

        if (model.MainImage is { Length: > 0 })
        {
            var error = await _images.ValidateAsync(model.MainImage);
            if (error is not null)
            {
                ModelState.AddModelError(nameof(model.MainImage), error);
            }
        }
    }

    private async Task FillCategoriesAsync(ProductFormViewModel model, int? includeInactiveId)
    {
        var categories = await _db.Categories
            .AsNoTracking()
            .Where(c => c.IsActive || c.Id == includeInactiveId)
            .OrderBy(c => c.Name)
            .Select(c => new { c.Id, c.Name, c.IsActive })
            .ToListAsync();

        model.Categories = categories
            .Select(c => new SelectListItem
            {
                Value = c.Id.ToString(),
                Text = c.IsActive ? c.Name : c.Name + " (désactivée)"
            })
            .ToList();
    }

    /// <summary>Remplace l'image principale ; retourne l'ancienne URL à supprimer du disque (ou null).</summary>
    private static string? ReplacePrimaryImage(Product product, string newUrl)
    {
        var primary = product.Images.FirstOrDefault(i => i.IsPrimary);
        string? oldUrl = null;

        if (primary is null)
        {
            product.Images.Add(new ProductImage { ImageUrl = newUrl, IsPrimary = true, DisplayOrder = 0 });
        }
        else
        {
            oldUrl = primary.ImageUrl;
            primary.ImageUrl = newUrl;
        }

        product.MainImageUrl = newUrl;
        return oldUrl;
    }
}
