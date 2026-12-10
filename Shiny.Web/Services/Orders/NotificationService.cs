using Microsoft.EntityFrameworkCore;
using Shiny.Web.Data;
using Shiny.Web.Models.Entities;
using Shiny.Web.ViewModels.Orders;

namespace Shiny.Web.Services.Orders;

public class NotificationService(ApplicationDbContext db) : INotificationService
{
    private const int PageSize = 15;

    public Task<int> UnreadCountAsync(string userId, CancellationToken ct = default)
        => db.Set<Notification>().CountAsync(n => n.UserId == userId && !n.IsRead, ct);

    public async Task<NotificationListViewModel> ListAsync(string userId, int page, CancellationToken ct = default)
    {
        var query = db.Set<Notification>().AsNoTracking().Where(n => n.UserId == userId);
        var total = await query.CountAsync(ct);
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);

        var items = await query
            .OrderByDescending(n => n.CreatedAt).ThenByDescending(n => n.Id)
            .Skip((page - 1) * PageSize).Take(PageSize)
            .Select(n => new NotificationViewModel
            {
                Id = n.Id,
                Title = n.Title,
                Message = n.Message,
                IsRead = n.IsRead,
                CreatedAt = n.CreatedAt,
                OrderNumber = n.Order != null ? n.Order.OrderNumber : null
            })
            .ToListAsync(ct);

        return new NotificationListViewModel
        {
            Items = items,
            Page = page,
            TotalPages = totalPages,
            UnreadCount = await UnreadCountAsync(userId, ct)
        };
    }

    public async Task<string?> MarkReadAsync(string userId, int notificationId, CancellationToken ct = default)
    {
        // « UserId == userId » dans la condition : on ne peut pas marquer la notification d'un autre.
        await db.Set<Notification>()
            .Where(n => n.Id == notificationId && n.UserId == userId && !n.IsRead)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true), ct);

        return await db.Set<Notification>().AsNoTracking()
            .Where(n => n.Id == notificationId && n.UserId == userId)
            .Select(n => n.Order != null ? n.Order.OrderNumber : null)
            .FirstOrDefaultAsync(ct);
    }

    public Task MarkAllReadAsync(string userId, CancellationToken ct = default)
        => db.Set<Notification>()
            .Where(n => n.UserId == userId && !n.IsRead)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true), ct);
}
