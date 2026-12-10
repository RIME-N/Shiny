using Shiny.Web.Services.Orders;
using Shiny.Web.Services.Stock;

namespace Shiny.Web.Extensions;

public static class StockExtensions
{
    /// <summary>
    /// Journal des mouvements de stock (partie 8, lot B). À appeler APRÈS AddShinyOrders() : l'enregistrement s'ajoute aux
    /// autres IOrderLifecycle, toutes les implémentations étant appelées lors d'une commande ou d'une annulation.
    /// </summary>
    public static IServiceCollection AddShinyStockJournal(this IServiceCollection services)
    {
        services.AddScoped<IStockMovementRecorder, StockMovementRecorder>();
        services.AddScoped<IOrderLifecycle, StockMovementLifecycle>();
        return services;
    }
}
