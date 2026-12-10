using Microsoft.Extensions.DependencyInjection.Extensions;
using Shiny.Web.Services.Dashboard;

namespace Shiny.Web.Extensions;

public static class DashboardExtensions
{
    /// <summary>Tableau de bord d'administration (partie 8, lot A).</summary>
    public static IServiceCollection AddShinyDashboard(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<IDashboardService, DashboardService>();
        return services;
    }
}
