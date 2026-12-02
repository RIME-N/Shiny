using Microsoft.EntityFrameworkCore;
using Shiny.Web.Data;
using Shiny.Web.Models.Entities;

namespace Shiny.Web.Services.Catalog;

/// <summary>Accès à MySQL pour le catalogue public (lecture seule, sans suivi des entités).</summary>
public class CatalogService(ApplicationDbContext db) : ICatalogService
{
    public async Task<CatalogPage> SearchAsync(CatalogFilter filter, CancellationToken ct = default)
    {
        var pageSize = Math.Clamp(filter.PageSize, 1, 60);
        var page = Math.Max(1, filter.Page);

        var query = CatalogQuery.Apply(db.Products.AsNoTracking(), filter);
        var total = await query.CountAsync(ct);

        var items = await query
            .Include(p => p.Category)
            .Include(p => p.Variants)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new CatalogPage(items, total, page, pageSize);
    }

    public Task<Product?> GetProductAsync(int id, CancellationToken ct = default)
        => db.Products
            .AsNoTracking()
            .AsSplitQuery()
            .Include(p => p.Category)
            .Include(p => p.Images)
            .Include(p => p.Variants)
            .FirstOrDefaultAsync(p => p.Id == id && p.IsActive && p.Category!.IsActive, ct);

    public async Task<IReadOnlyList<Product>> GetLatestAsync(int count, CancellationToken ct = default)
        => await CatalogQuery.Apply(db.Products.AsNoTracking(), new CatalogFilter { Sort = CatalogSort.Newest })
            .Include(p => p.Category)
            .Include(p => p.Variants)
            .Take(Math.Clamp(count, 1, 24))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Product>> GetRelatedAsync(int productId, int categoryId, int count, CancellationToken ct = default)
        => await CatalogQuery.Apply(db.Products.AsNoTracking(), new CatalogFilter { CategoryId = categoryId })
            .Where(p => p.Id != productId)
            .Include(p => p.Category)
            .Include(p => p.Variants)
            .Take(Math.Clamp(count, 1, 12))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<CategorySummary>> GetCategorySummariesAsync(CancellationToken ct = default)
        => await db.Categories
            .AsNoTracking()
            .Where(c => c.IsActive)
            .OrderBy(c => c.Id)
            .Select(c => new CategorySummary(c.Id, c.Name, c.Description, c.Products.Count(p => p.IsActive)))
            .ToListAsync(ct);
}
