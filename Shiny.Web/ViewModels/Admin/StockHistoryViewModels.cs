using Shiny.Web.Models.Entities;

namespace Shiny.Web.ViewModels.Admin;

public class StockMovementRowViewModel
{
    public int Id { get; set; }
    public DateTime CreatedAt { get; set; }
    public int ProductId { get; set; }
    public int VariantId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string VariantName { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public int Delta { get; set; }
    public StockMovementReason Reason { get; set; }
    public int? OrderId { get; set; }
    public string? OrderNumber { get; set; }
    public string? Author { get; set; }
    public string? Note { get; set; }

    public string ReasonLabel => Reason switch
    {
        StockMovementReason.InitialStock => "Stock initial",
        StockMovementReason.ManualAdjustment => "Correction manuelle",
        StockMovementReason.OrderPlaced => "Commande",
        StockMovementReason.OrderCancelled => "Annulation",
        _ => string.Empty
    };
}

public class StockHistoryViewModel
{
    public int? VariantId { get; set; }

    /// <summary>Titre quand l'historique est celui d'une seule variante.</summary>
    public string? VariantTitle { get; set; }
    public StockMovementReason? Reason { get; set; }
    public AdminPagedResult<StockMovementRowViewModel> Result { get; set; } = new();
}
