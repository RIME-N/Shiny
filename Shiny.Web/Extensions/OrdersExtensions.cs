using Microsoft.Extensions.DependencyInjection.Extensions;
using Shiny.Web.Services.Orders;

namespace Shiny.Web.Extensions;

public static class OrdersExtensions
{
    /// <summary>
    /// Commande et validation (partie 6, lot A). À appeler APRÈS AddShinyFavoritesAndPromo().
    /// Les implémentations de <see cref="IOrderLifecycle"/> s'ajoutent (le lot B ajoute la sienne) : toutes sont appelées.
    /// </summary>
    public static IServiceCollection AddShinyOrders(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<ICheckoutService, CheckoutService>();
        services.AddScoped<IOrderLifecycle, NullOrderLifecycle>();
        return services;
    }
}
