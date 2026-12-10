using Shiny.Web.Services.Orders;

namespace Shiny.Web.Extensions;

public static class OrderTrackingExtensions
{
    /// <summary>
    /// Suivi des commandes et notifications (partie 6, lot B). À appeler APRÈS AddShinyOrders() :
    /// l'enregistrement s'ajoute à celui du lot A, les deux sont appelés lors d'une commande.
    /// </summary>
    public static IServiceCollection AddShinyOrderTracking(this IServiceCollection services)
    {
        services.AddScoped<IOrderLifecycle, OrderTrackingLifecycle>();
        services.AddScoped<IOrderQueryService, OrderQueryService>();
        services.AddScoped<IOrderStatusService, OrderStatusService>();
        services.AddScoped<INotificationService, NotificationService>();
        return services;
    }
}
