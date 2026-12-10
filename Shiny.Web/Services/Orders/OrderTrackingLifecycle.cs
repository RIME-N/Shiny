using Shiny.Web.Data;
using Shiny.Web.Models;
using Shiny.Web.Models.Entities;

namespace Shiny.Web.Services.Orders;

/// <summary>
/// Lot B : à la création et à chaque changement de statut, ajoute la ligne d'historique et la notification du client.
/// Les lignes sont enregistrées avec la commande, dans la même transaction.
/// </summary>
public class OrderTrackingLifecycle(ApplicationDbContext db) : IOrderLifecycle
{
    public void OnCreated(Order order)
    {
        db.Set<OrderStatusHistory>().Add(new OrderStatusHistory
        {
            OrderId = order.Id,
            OldStatus = null,
            NewStatus = OrderStatus.Pending,
            ChangedAt = order.OrderDate,
            ChangedByUserId = order.UserId
        });

        Notify(order, "Commande enregistrée",
            $"Votre commande {order.OrderNumber} d'un montant de {Money.Format(order.TotalAmount)} a bien été reçue. " +
            "Elle sera traitée dès sa confirmation.");
    }

    public void OnStatusChanged(Order order, OrderStatus oldStatus, OrderStatus newStatus, string? changedByUserId)
    {
        db.Set<OrderStatusHistory>().Add(new OrderStatusHistory
        {
            OrderId = order.Id,
            OldStatus = oldStatus,
            NewStatus = newStatus,
            ChangedAt = DateTime.UtcNow,
            ChangedByUserId = changedByUserId
        });

        var byClient = changedByUserId is not null && changedByUserId == order.UserId;
        var (title, message) = newStatus switch
        {
            OrderStatus.Confirmed => ("Commande confirmée", $"Votre commande {order.OrderNumber} a été confirmée."),
            OrderStatus.Preparing => ("Commande en préparation", $"Votre commande {order.OrderNumber} est en cours de préparation."),
            OrderStatus.Shipping => ("Commande en livraison", $"Votre commande {order.OrderNumber} est en cours de livraison. Préparez le montant de {Money.Format(order.TotalAmount)}."),
            OrderStatus.Delivered => ("Commande livrée", $"Votre commande {order.OrderNumber} a été livrée. Vous pouvez maintenant donner votre avis sur vos produits."),
            OrderStatus.Cancelled when byClient => ("Commande annulée", $"Vous avez annulé la commande {order.OrderNumber}."),
            OrderStatus.Cancelled => ("Commande annulée", $"Votre commande {order.OrderNumber} a été annulée par la boutique. Contactez-nous pour plus d'informations."),
            _ => (string.Empty, string.Empty)
        };

        if (title.Length > 0)
        {
            Notify(order, title, message);
        }
    }

    private void Notify(Order order, string title, string message)
        => db.Set<Notification>().Add(new Notification
        {
            UserId = order.UserId,
            OrderId = order.Id,
            Title = title,
            Message = message,
            IsRead = false,
            CreatedAt = DateTime.UtcNow
        });
}
