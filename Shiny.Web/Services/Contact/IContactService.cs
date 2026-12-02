using Shiny.Web.Models.Entities;

namespace Shiny.Web.Services.Contact;

public interface IContactService
{
    Task SaveAsync(ContactMessage message, CancellationToken ct = default);

    /// <summary>Nombre de messages envoyés depuis cette adresse e-mail depuis la date donnée (UTC).</summary>
    Task<int> CountRecentAsync(string email, DateTime sinceUtc, CancellationToken ct = default);
}
