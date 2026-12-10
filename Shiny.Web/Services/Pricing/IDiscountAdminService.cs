using Shiny.Web.Models.Entities;
using Shiny.Web.ViewModels.Pricing;

namespace Shiny.Web.Services.Pricing;

public enum DiscountSaveResult
{
    Saved,
    NotFound,
    ProductNotFound,
    Overlap,
    PriceTooLow
}

public interface IDiscountAdminService
{
    Task<DiscountListViewModel> ListAsync(string? query, string? state, int page, CancellationToken ct = default);
    Task<ProductDiscount?> GetAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<DiscountProductOption>> ProductOptionsAsync(CancellationToken ct = default);

    /// <summary>Crée (id = 0) ou modifie une solde. Refuse un chevauchement avec une autre solde active du même produit.</summary>
    Task<DiscountSaveResult> SaveAsync(int id, DiscountFormViewModel form, CancellationToken ct = default);

    Task<bool> SetActiveAsync(int id, bool isActive, CancellationToken ct = default);
    Task<bool> DeleteAsync(int id, CancellationToken ct = default);
}
