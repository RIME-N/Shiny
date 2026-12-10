using Shiny.Web.Models.Entities;

namespace Shiny.Web.Services.Stock;

/// <summary>
/// Écrit une ligne dans le journal des stocks. Comme <see cref="Orders.IOrderLifecycle"/>, la méthode AJOUTE la ligne
/// au contexte sans SaveChanges : elle est enregistrée avec la modification de stock elle-même, dans la même transaction.
/// </summary>
public interface IStockMovementRecorder
{
    void Record(int variantId, int delta, StockMovementReason reason, string? userId = null, int? orderId = null, string? note = null);
}
