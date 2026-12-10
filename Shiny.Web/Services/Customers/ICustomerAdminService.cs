using Shiny.Web.ViewModels.Customers;

namespace Shiny.Web.Services.Customers;

public enum CustomerChangeResult
{
    Changed,
    NotFound,
    NotAllowed
}

public interface ICustomerAdminService
{
    Task<CustomerListViewModel> ListAsync(string? query, string? state, int page, CancellationToken ct = default);
    Task<CustomerDetailsViewModel?> GetAsync(string id, string currentAdminId, CancellationToken ct = default);

    /// <summary>Active ou désactive un compte CLIENT. Un administrateur (ou soi-même) ne peut pas être désactivé ici.</summary>
    Task<CustomerChangeResult> SetActiveAsync(string id, bool active, string currentAdminId, CancellationToken ct = default);
}
