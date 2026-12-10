using Microsoft.EntityFrameworkCore;
using Shiny.Web.Data;
using Shiny.Web.Models.Entities;
using Shiny.Web.ViewModels.Contact;

namespace Shiny.Web.Services.Contact;

public class ContactAdminService(ApplicationDbContext db) : IContactAdminService
{
    private const int PageSize = 15;

    public async Task<ContactListViewModel> ListAsync(string? query, ContactStatus? status, int page, CancellationToken ct = default)
    {
        var all = db.ContactMessages.AsNoTracking();
        var messages = all;

        var text = (query ?? string.Empty).Trim();
        if (text.Length > 0)
        {
            messages = messages.Where(m =>
                m.Name.Contains(text) || m.Email.Contains(text) || m.Subject.Contains(text) || m.Message.Contains(text));
        }

        if (status is not null)
        {
            messages = messages.Where(m => m.Status == status);
        }

        var total = await messages.CountAsync(ct);
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);

        var items = await messages
            .OrderByDescending(m => m.CreatedAt).ThenByDescending(m => m.Id)
            .Skip((page - 1) * PageSize).Take(PageSize)
            .Select(m => new ContactRowViewModel
            {
                Id = m.Id, Name = m.Name, Email = m.Email, Subject = m.Subject,
                Status = m.Status, CreatedAt = m.CreatedAt, FromCustomer = m.UserId != null
            })
            .ToListAsync(ct);

        return new ContactListViewModel
        {
            Items = items, Page = page, TotalPages = totalPages, TotalCount = total,
            Query = text.Length > 0 ? text : null, Status = status,
            NewCount = await all.CountAsync(m => m.Status == ContactStatus.New, ct),
            InProgressCount = await all.CountAsync(m => m.Status == ContactStatus.InProgress, ct),
            HandledCount = await all.CountAsync(m => m.Status == ContactStatus.Handled, ct)
        };
    }

    public Task<ContactDetailsViewModel?> GetAsync(int id, CancellationToken ct = default)
        => db.ContactMessages.AsNoTracking()
            .Where(m => m.Id == id)
            .Select(m => new ContactDetailsViewModel
            {
                Id = m.Id, Name = m.Name, Email = m.Email, PhoneNumber = m.PhoneNumber, Subject = m.Subject,
                Message = m.Message, Status = m.Status, CreatedAt = m.CreatedAt, CustomerId = m.UserId
            })
            .FirstOrDefaultAsync(ct);

    public async Task<bool> SetStatusAsync(int id, ContactStatus status, CancellationToken ct = default)
    {
        if (!Enum.IsDefined(status))
        {
            return false;
        }

        return await db.ContactMessages.Where(m => m.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(m => m.Status, status), ct) > 0;
    }

    public Task<int> NewCountAsync(CancellationToken ct = default)
        => db.ContactMessages.CountAsync(m => m.Status == ContactStatus.New, ct);
}
