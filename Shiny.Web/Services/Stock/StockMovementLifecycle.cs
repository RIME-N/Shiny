using Shiny.Web.Models.Entities;
using Shiny.Web.Services.Orders;

namespace Shiny.Web.Services.Stock;

/// <summary>
/// Deuxième implémentation de <see cref="IOrderLifecycle"/> (partie 8, lot B) : journalise les sorties de stock d'une commande
/// et les remises en stock d'une annulation. Elle s'ajoute à celle du suivi des commandes ; toutes sont appelées.
/// </summary>
public class StockMovementLifecycle(IStockMovementRecorder recorder) : IOrderLifecycle
{
    public void OnCreated(Order order)
    {
        foreach (var item in order.Items)
        {
            recorder.Record(item.ProductVariantId, -item.Quantity, StockMovementReason.OrderPlaced,
                userId: order.UserId, orderId: order.Id, note: $"Commande {order.OrderNumber}");
        }
    }

    public void OnStatusChanged(Order order, OrderStatus oldStatus, OrderStatus newStatus, string? changedByUserId)
    {
        // Les lignes ne sont fournies que lorsque le stock est réellement remis (voir OrderStatusService).
        if (newStatus != OrderStatus.Cancelled || !OrderRules.RestoresStockOnCancel(oldStatus))
        {
            return;
        }

        foreach (var item in order.Items)
        {
            recorder.Record(item.ProductVariantId, item.Quantity, StockMovementReason.OrderCancelled,
                userId: changedByUserId, orderId: order.Id, note: $"Annulation de la commande {order.OrderNumber}");
        }
    }
}
