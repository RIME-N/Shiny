using Microsoft.Extensions.DependencyInjection.Extensions;
using Shiny.Web.Services.Catalog;
using Shiny.Web.Services.Pricing;

namespace Shiny.Web.Extensions;

public static class PricingExtensions
{
    /// <summary>Soldes et prix appliqués (partie 5, lot A).</summary>
    public static IServiceCollection AddShinyPricing(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<IPriceService, PriceService>();
        services.AddScoped<IDiscountAdminService, DiscountAdminService>();
        services.AddScoped<ProductViewFactory>();
        return services;
    }
}
