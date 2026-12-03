using Microsoft.Extensions.DependencyInjection.Extensions;
using Shiny.Web.Services.Carts;

namespace Shiny.Web.Extensions;

public static class CartExtensions
{
    /// <summary>Services du panier (partie 4, lot A).</summary>
    public static IServiceCollection AddShinyCart(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<ICartService, CartService>();
        return services;
    }
}
