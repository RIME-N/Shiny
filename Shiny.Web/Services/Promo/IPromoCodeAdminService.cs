using Shiny.Web.Models.Entities;
using Shiny.Web.ViewModels.Promo;

namespace Shiny.Web.Services.Promo;

public enum PromoDeleteResult { Deleted, NotFound, HasUsages }

/// <summary>Administration des codes promo (cahier des charges, § 11.5).</summary>
public interface IPromoCodeAdminService
{
    Task<PromoCodeListViewModel> ListAsync(string? query, string? state, int page, CancellationToken ct = default);
    Task<PromoCode?> GetAsync(int id, CancellationToken ct = default);

    /// <summary>Retourne false si le code existe déjà (casse ignorée).</summary>
    Task<bool> CreateAsync(PromoCodeFormViewModel form, CancellationToken ct = default);

    /// <summary>Retourne false si un AUTRE code porte déjà ce nom ; null si le code n'existe plus.</summary>
    Task<bool?> UpdateAsync(int id, PromoCodeFormViewModel form, CancellationToken ct = default);

    Task<bool> SetActiveAsync(int id, bool isActive, CancellationToken ct = default);

    /// <summary>Un code déjà utilisé ne se supprime pas : il se désactive (l'historique des commandes reste exact).</summary>
    Task<PromoDeleteResult> DeleteAsync(int id, CancellationToken ct = default);
}
