using Microsoft.EntityFrameworkCore;
using Shiny.Web.Data;
using Shiny.Web.Models.Entities;

namespace Shiny.Web.Services.Contact;

public class ContactService(ApplicationDbContext db) : IContactService
{
    public async Task SaveAsync(ContactMessage message, CancellationToken ct = default)
    {
        message.Status = ContactStatus.New;
        message.CreatedAt = DateTime.UtcNow;

        db.ContactMessages.Add(message);
        await db.SaveChangesAsync(ct);
    }

    public Task<int> CountRecentAsync(string email, DateTime sinceUtc, CancellationToken ct = default)
        => db.ContactMessages.CountAsync(m => m.Email == email && m.CreatedAt >= sinceUtc, ct);
}
