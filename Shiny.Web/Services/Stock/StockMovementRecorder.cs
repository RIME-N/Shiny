using Shiny.Web.Data;
using Shiny.Web.Models.Entities;

namespace Shiny.Web.Services.Stock;

public class StockMovementRecorder(ApplicationDbContext db) : IStockMovementRecorder
{
    public void Record(int variantId, int delta, StockMovementReason reason, string? userId = null, int? orderId = null, string? note = null)
    {
        if (delta == 0)
        {
            return;
        }

        db.Set<StockMovement>().Add(new StockMovement
        {
            ProductVariantId = variantId,
            Delta = delta,
            Reason = reason,
            UserId = userId,
            OrderId = orderId,
            Note = note is { Length: > 200 } ? note[..200] : note,
            CreatedAt = DateTime.UtcNow
        });
    }
}
