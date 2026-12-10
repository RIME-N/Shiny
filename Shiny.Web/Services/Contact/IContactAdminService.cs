using Shiny.Web.Models.Entities;
using Shiny.Web.ViewModels.Contact;

namespace Shiny.Web.Services.Contact;

public interface IContactAdminService
{
    Task<ContactListViewModel> ListAsync(string? query, ContactStatus? status, int page, CancellationToken ct = default);
    Task<ContactDetailsViewModel?> GetAsync(int id, CancellationToken ct = default);

    /// <summary>Change le statut. Retourne false si le message n'existe pas.</summary>
    Task<bool> SetStatusAsync(int id, ContactStatus status, CancellationToken ct = default);

    Task<int> NewCountAsync(CancellationToken ct = default);
}
