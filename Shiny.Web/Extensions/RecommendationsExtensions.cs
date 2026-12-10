using Microsoft.Extensions.DependencyInjection.Extensions;
using Shiny.Web.Services.Recommendations;

namespace Shiny.Web.Extensions;

public static class RecommendationsExtensions
{
    /// <summary>Meilleures ventes et suggestions (partie 7, lot B).</summary>
    public static IServiceCollection AddShinyRecommendations(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<IRecommendationService, RecommendationService>();
        return services;
    }
}
