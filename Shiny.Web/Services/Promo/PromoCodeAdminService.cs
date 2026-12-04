using Microsoft.EntityFrameworkCore;
using Shiny.Web.Data;
using Shiny.Web.Models.Entities;
using Shiny.Web.ViewModels.Promo;

namespace Shiny.Web.Services.Promo;

public class PromoCodeAdminService(ApplicationDbContext db, TimeProvider timeProvider) : IPromoCodeAdminService
{
    private const int PageSize = 15;

    public async Task<PromoCodeListViewModel> ListAsync(string? query, string? state, int page, CancellationToken ct = default)
    {
        var today = PromoRules.Today(timeProvider.GetUtcNow());
        var codes = db.Set<PromoCode>().AsNoTracking().AsQueryable();

        var q = PromoRules.Normalize(query);
        if (q.Length > 0)
        {
            codes = codes.Where(c => c.Code.Contains(q) || (c.Description != null && c.Description.Contains(query!.Trim())));
        }

        // Les mêmes définitions que PromoRules.StatusOf, exprimées en SQL.
        codes = state switch
        {
            "active" => codes.Where(c => c.IsActive && c.StartDate <= today && c.EndDate >= today
                                         && (c.GlobalUsageLimit == null || c.UsageCount < c.GlobalUsageLimit)),
            "inactive" => codes.Where(c => !c.IsActive),
            "scheduled" => codes.Where(c => c.IsActive && c.StartDate > today),
            "expired" => codes.Where(c => c.IsActive && c.EndDate < today),
            _ => codes
        };

        var total = await codes.CountAsync(ct);
        var pages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        var current = Math.Clamp(page, 1, pages);

        var rows = await codes
            .OrderByDescending(c => c.CreatedAt).ThenByDescending(c => c.Id)
            .Skip((current - 1) * PageSize).Take(PageSize)
            .ToListAsync(ct);

        return new PromoCodeListViewModel
        {
            Query = query,
            State = state,
            Page = current,
            TotalPages = pages,
            TotalCount = total,
            Items = rows.Select(c => new PromoCodeRowViewModel
            {
                Id = c.Id,
                Code = c.Code,
                Description = c.Description,
                ValueLabel = PromoRules.DescribeValue(c),
                MinimumOrderAmount = c.MinimumOrderAmount,
                StartDate = c.StartDate,
                EndDate = c.EndDate,
                UsageCount = c.UsageCount,
                GlobalUsageLimit = c.GlobalUsageLimit,
                PerUserUsageLimit = c.PerUserUsageLimit,
                IsActive = c.IsActive,
                CanCombine = c.CanCombineWithProductDiscounts,
                Status = PromoRules.StatusOf(c, today)
            }).ToList()
        };
    }

    public Task<PromoCode?> GetAsync(int id, CancellationToken ct = default)
        => db.Set<PromoCode>().AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, ct);

    public async Task<bool> CreateAsync(PromoCodeFormViewModel form, CancellationToken ct = default)
    {
        var code = PromoRules.Normalize(form.Code);
        if (await db.Set<PromoCode>().AnyAsync(c => c.Code == code, ct))
        {
            return false;
        }

        var entity = new PromoCode { CreatedAt = DateTime.UtcNow };
        form.ApplyTo(entity);
        db.Set<PromoCode>().Add(entity);

        try
        {
            await db.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateException)
        {
            // Deux créations simultanées du même code : l'index unique a refusé la seconde.
            db.ChangeTracker.Clear();
            return false;
        }
    }

    public async Task<bool?> UpdateAsync(int id, PromoCodeFormViewModel form, CancellationToken ct = default)
    {
        var entity = await db.Set<PromoCode>().FirstOrDefaultAsync(c => c.Id == id, ct);
        if (entity is null)
        {
            return null;
        }

        var code = PromoRules.Normalize(form.Code);
        if (await db.Set<PromoCode>().AnyAsync(c => c.Code == code && c.Id != id, ct))
        {
            return false;
        }

        form.ApplyTo(entity);
        entity.UpdatedAt = DateTime.UtcNow;

        try
        {
            await db.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            return false;
        }
    }

    public async Task<bool> SetActiveAsync(int id, bool isActive, CancellationToken ct = default)
        => await db.Set<PromoCode>().Where(c => c.Id == id)
               .ExecuteUpdateAsync(s => s.SetProperty(c => c.IsActive, isActive).SetProperty(c => c.UpdatedAt, DateTime.UtcNow), ct) > 0;

    public async Task<PromoDeleteResult> DeleteAsync(int id, CancellationToken ct = default)
    {
        var entity = await db.Set<PromoCode>().FirstOrDefaultAsync(c => c.Id == id, ct);
        if (entity is null)
        {
            return PromoDeleteResult.NotFound;
        }

        if (entity.UsageCount > 0 || await db.Set<PromoCodeUsage>().AnyAsync(u => u.PromoCodeId == id, ct))
        {
            return PromoDeleteResult.HasUsages;
        }

        db.Set<PromoCode>().Remove(entity);   // les paniers qui l'utilisaient le perdent (cascade)
        await db.SaveChangesAsync(ct);
        return PromoDeleteResult.Deleted;
    }
}
