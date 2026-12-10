using Shiny.Web.ViewModels.Dashboard;

namespace Shiny.Web.Services.Dashboard;

public interface IDashboardService
{
    /// <summary>Statistiques de la période (jours de Tunisie). Les ventes ne comptent que les commandes livrées.</summary>
    Task<DashboardViewModel> GetAsync(DateOnly from, DateOnly to, CancellationToken ct = default);
}
