using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Shiny.Web.Data;
using Shiny.Web.Models.Entities;
using Shiny.Web.Services.Stock;
using Shiny.Web.ViewModels.Admin;

namespace Shiny.Web.Areas.Admin.Controllers;

/// <summary>
/// Vue d'ensemble des stocks par variante, avec mise à jour rapide.
/// L'historique des mouvements de stock est ajouté en partie 8 (lot B) : toute modification passe par l'action Update.
/// </summary>
public class StockController : CatalogAdminControllerBase
{
    private const int PageSize = 15;

    private readonly ApplicationDbContext _db;
    private readonly IStockMovementRecorder _movements;

    public StockController(ApplicationDbContext db, IStockMovementRecorder movements)
    {
        _db = db;
        _movements = movements;
    }

    public async Task<IActionResult> Index(string? filter, string? search, int page = 1)
    {
        var normalizedFilter = filter is "low" or "out" ? filter : "all";
        var term = search?.Trim();

        var variants = _db.ProductVariants.AsNoTracking();

        if (!string.IsNullOrEmpty(term))
        {
            variants = variants.Where(v =>
                v.Product!.Name.Contains(term) || v.Sku.Contains(term) || v.VariantName.Contains(term));
        }

        var outCount = await _db.ProductVariants.CountAsync(v => v.StockQuantity <= 0);
        var lowCount = await _db.ProductVariants.CountAsync(v =>
            v.StockQuantity > 0 && v.StockQuantity <= v.LowStockThreshold);

        variants = normalizedFilter switch
        {
            "out" => variants.Where(v => v.StockQuantity <= 0),
            "low" => variants.Where(v => v.StockQuantity > 0 && v.StockQuantity <= v.LowStockThreshold),
            _ => variants
        };

        var total = await variants.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        var currentPage = Math.Clamp(page, 1, totalPages);

        var rows = await variants
            .OrderBy(v => v.StockQuantity)
            .ThenBy(v => v.Product!.Name)
            .ThenBy(v => v.Id)
            .Skip((currentPage - 1) * PageSize)
            .Take(PageSize)
            .Select(v => new StockRowViewModel
            {
                VariantId = v.Id,
                ProductId = v.ProductId,
                ProductName = v.Product!.Name,
                VariantName = v.VariantName,
                ColorName = v.ColorName,
                ColorCode = v.ColorCode,
                Sku = v.Sku,
                StockQuantity = v.StockQuantity,
                LowStockThreshold = v.LowStockThreshold,
                IsActive = v.IsActive,
                ProductIsActive = v.Product!.IsActive
            })
            .ToListAsync();

        return View(new StockListViewModel
        {
            Filter = normalizedFilter,
            Search = term,
            OutCount = outCount,
            LowCount = lowCount,
            Result = new AdminPagedResult<StockRowViewModel>
            {
                Items = rows,
                Page = currentPage,
                PageSize = PageSize,
                TotalCount = total
            }
        });
    }

    /// <summary>Journal des mouvements de stock (partie 8, lot B), de toutes les variantes ou d'une seule.</summary>
    public async Task<IActionResult> History(int? variantId, StockMovementReason? reason, int page = 1)
    {
        var movements = _db.Set<StockMovement>().AsNoTracking().AsQueryable();
        string? title = null;

        if (variantId is int vid)
        {
            movements = movements.Where(m => m.ProductVariantId == vid);
            title = await _db.ProductVariants.AsNoTracking()
                .Where(v => v.Id == vid)
                .Select(v => v.Product!.Name + " — " + v.VariantName)
                .FirstOrDefaultAsync();

            if (title is null)
            {
                return NotFound();
            }
        }

        if (reason is not null)
        {
            movements = movements.Where(m => m.Reason == reason);
        }

        var total = await movements.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        var currentPage = Math.Clamp(page, 1, totalPages);

        var rows = await movements
            .OrderByDescending(m => m.CreatedAt).ThenByDescending(m => m.Id)
            .Skip((currentPage - 1) * PageSize).Take(PageSize)
            .Select(m => new StockMovementRowViewModel
            {
                Id = m.Id,
                CreatedAt = m.CreatedAt,
                ProductId = m.ProductVariant!.ProductId,
                VariantId = m.ProductVariantId,
                ProductName = m.ProductVariant!.Product!.Name,
                VariantName = m.ProductVariant!.VariantName,
                Sku = m.ProductVariant!.Sku,
                Delta = m.Delta,
                Reason = m.Reason,
                OrderId = m.OrderId,
                OrderNumber = m.Order != null ? m.Order.OrderNumber : null,
                Author = m.User != null ? m.User.FirstName + " " + m.User.LastName : null,
                Note = m.Note
            })
            .ToListAsync();

        return View(new StockHistoryViewModel
        {
            VariantId = variantId,
            VariantTitle = title,
            Reason = reason,
            Result = new AdminPagedResult<StockMovementRowViewModel> { Items = rows, Page = currentPage, PageSize = PageSize, TotalCount = total }
        });
    }

    [HttpPost]
    public async Task<IActionResult> Update(StockUpdateInput input)
    {
        var back = new { filter = input.Filter, search = input.Search, page = input.Page };

        if (!ModelState.IsValid)
        {
            Failure("Quantité ou seuil invalide : saisissez des nombres entiers positifs ou nuls.");
            return RedirectToAction(nameof(Index), back);
        }

        var variant = await _db.ProductVariants
            .Include(v => v.Product)
            .FirstOrDefaultAsync(v => v.Id == input.VariantId);

        if (variant is null)
        {
            return NotFound();
        }

        var before = variant.StockQuantity;
        variant.StockQuantity = input.StockQuantity;
        variant.LowStockThreshold = input.LowStockThreshold;

        // Journal (partie 8, lot B) : écrit avec la modification, dans le même SaveChanges.
        _movements.Record(variant.Id, input.StockQuantity - before, StockMovementReason.ManualAdjustment,
            userId: User.FindFirstValue(ClaimTypes.NameIdentifier), note: $"Stock {before} → {input.StockQuantity}");
        await _db.SaveChangesAsync();

        Success($"Stock mis à jour : {variant.Product?.Name} — {variant.VariantName} : {variant.StockQuantity} en stock.");
        return RedirectToAction(nameof(Index), back);
    }
}
