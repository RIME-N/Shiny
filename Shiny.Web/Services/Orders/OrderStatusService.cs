using Microsoft.EntityFrameworkCore;
using Shiny.Web.Data;
using Shiny.Web.Models.Entities;

namespace Shiny.Web.Services.Orders;

public class OrderStatusService(
    ApplicationDbContext db,
    IEnumerable<IOrderLifecycle> lifecycles,
    ILogger<OrderStatusService> logger) : IOrderStatusService
{
    public async Task<OrderChangeResult> ChangeByAdminAsync(int orderId, OrderStatus newStatus, string adminUserId, CancellationToken ct = default)
    {
        var order = await db.Set<Order>().AsNoTracking()
            .Where(o => o.Id == orderId)
            .Select(o => new OrderSnapshot(o.Id, o.OrderNumber, o.UserId, o.Status, o.TotalAmount, o.PromoCodeId))
            .FirstOrDefaultAsync(ct);

        return order is null ? OrderChangeResult.NotFound : await ApplyAsync(order, newStatus, adminUserId, ct);
    }

    public async Task<OrderChangeResult> CancelByClientAsync(string userId, string orderNumber, CancellationToken ct = default)
    {
        var number = (orderNumber ?? string.Empty).Trim().ToUpperInvariant();

        var order = await db.Set<Order>().AsNoTracking()
            .Where(o => o.OrderNumber == number)
            .Select(o => new OrderSnapshot(o.Id, o.OrderNumber, o.UserId, o.Status, o.TotalAmount, o.PromoCodeId))
            .FirstOrDefaultAsync(ct);

        if (order is null)
        {
            return OrderChangeResult.NotFound;
        }

        // Commande d'un autre client : refus, jamais de modification (TC16).
        if (order.UserId != userId)
        {
            return OrderChangeResult.Forbidden;
        }

        if (!OrderRules.CanClientCancel(order.Status))
        {
            return OrderChangeResult.InvalidTransition;
        }

        return await ApplyAsync(order, OrderStatus.Cancelled, userId, ct);
    }

    private async Task<OrderChangeResult> ApplyAsync(OrderSnapshot order, OrderStatus newStatus, string changedBy, CancellationToken ct)
    {
        if (!OrderRules.CanTransition(order.Status, newStatus))
        {
            return OrderChangeResult.InvalidTransition;
        }

        var oldStatus = order.Status;
        var cancelling = newStatus == OrderStatus.Cancelled;

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        try
        {
            // « Réserver » la transition : si une autre requête a déjà changé le statut (double clic, deux administrateurs),
            // aucune ligne n'est modifiée et rien d'autre ne se produit (le stock n'est restitué qu'une seule fois).
            var now = DateTime.UtcNow;
            var paymentStatus = newStatus switch
            {
                OrderStatus.Delivered => PaymentStatus.PaidOnDelivery,
                OrderStatus.Cancelled => PaymentStatus.Cancelled,
                _ => PaymentStatus.PayableOnDelivery
            };

            var claimed = await db.Set<Order>()
                .Where(o => o.Id == order.Id && o.Status == oldStatus)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(o => o.Status, newStatus)
                    .SetProperty(o => o.PaymentStatus, paymentStatus)
                    .SetProperty(o => o.UpdatedAt, now), ct);

            if (claimed == 0)
            {
                await tx.RollbackAsync(ct);
                return OrderChangeResult.InvalidTransition;
            }

            IReadOnlyList<RestoredLine> restored = [];
            if (cancelling && OrderRules.RestoresStockOnCancel(oldStatus))
            {
                restored = await RestoreStockAsync(order.Id, ct);
                await ReleasePromoAsync(order, ct);
            }

            // Les lignes remises en stock sont transmises aux lifecycles (journal des stocks, partie 8).
            var snapshot = ToOrder(order, newStatus);
            foreach (var line in restored)
            {
                snapshot.Items.Add(new OrderItem { OrderId = order.Id, ProductVariantId = line.VariantId, Quantity = line.Quantity });
            }

            foreach (var lifecycle in lifecycles)
            {
                lifecycle.OnStatusChanged(snapshot, oldStatus, newStatus, changedBy);
            }

            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return OrderChangeResult.Changed;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Échec du changement de statut de la commande {OrderNumber}.", order.OrderNumber);
            try { await tx.RollbackAsync(CancellationToken.None); } catch { /* transaction déjà terminée */ }
            db.ChangeTracker.Clear();
            throw;
        }
    }

    /// <summary>Remet en stock les quantités de la commande, une instruction par variante (aucune lecture-puis-écriture).</summary>
    private async Task<IReadOnlyList<RestoredLine>> RestoreStockAsync(int orderId, CancellationToken ct)
    {
        var lines = await db.Set<OrderItem>().AsNoTracking()
            .Where(i => i.OrderId == orderId)
            .GroupBy(i => i.ProductVariantId)
            .Select(g => new { VariantId = g.Key, Quantity = g.Sum(i => i.Quantity) })
            .ToListAsync(ct);

        foreach (var line in lines.OrderBy(l => l.VariantId))
        {
            var quantity = line.Quantity;
            await db.ProductVariants
                .Where(v => v.Id == line.VariantId)
                .ExecuteUpdateAsync(s => s.SetProperty(v => v.StockQuantity, v => v.StockQuantity + quantity), ct);
        }

        return lines.Select(l => new RestoredLine(l.VariantId, l.Quantity)).ToList();
    }

    private sealed record RestoredLine(int VariantId, int Quantity);

    /// <summary>Une commande annulée ne compte plus dans l'utilisation du code promo (limites globale et par client).</summary>
    private async Task ReleasePromoAsync(OrderSnapshot order, CancellationToken ct)
    {
        if (order.PromoCodeId is null)
        {
            return;
        }

        var removed = await db.Set<PromoCodeUsage>()
            .Where(u => u.OrderId == order.Id)
            .ExecuteDeleteAsync(ct);

        if (removed > 0)
        {
            var codeId = order.PromoCodeId.Value;
            await db.Set<PromoCode>()
                .Where(p => p.Id == codeId && p.UsageCount > 0)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.UsageCount, p => p.UsageCount - removed), ct);
        }
    }

    private static Order ToOrder(OrderSnapshot s, OrderStatus status) => new()
    {
        Id = s.Id,
        OrderNumber = s.OrderNumber,
        UserId = s.UserId,
        Status = status,
        TotalAmount = s.TotalAmount,
        PromoCodeId = s.PromoCodeId
    };

    private sealed record OrderSnapshot(int Id, string OrderNumber, string UserId, OrderStatus Status, decimal TotalAmount, int? PromoCodeId);
}
