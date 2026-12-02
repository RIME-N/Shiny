using System.ComponentModel.DataAnnotations;

namespace Shiny.Web.ViewModels.Admin;

public enum StockState
{
    Ok,
    Low,
    Out
}

public class StockRowViewModel
{
    public int VariantId { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string VariantName { get; set; } = string.Empty;
    public string? ColorName { get; set; }
    public string? ColorCode { get; set; }
    public string Sku { get; set; } = string.Empty;
    public int StockQuantity { get; set; }
    public int LowStockThreshold { get; set; }
    public bool IsActive { get; set; }
    public bool ProductIsActive { get; set; }

    /// <summary>Rupture à 0 ; stock faible lorsque la quantité est inférieure ou égale au seuil.</summary>
    public StockState State =>
        StockQuantity <= 0 ? StockState.Out
        : StockQuantity <= LowStockThreshold ? StockState.Low
        : StockState.Ok;
}

public class StockListViewModel
{
    /// <summary>all, low ou out.</summary>
    public string Filter { get; set; } = "all";
    public string? Search { get; set; }
    public int OutCount { get; set; }
    public int LowCount { get; set; }
    public AdminPagedResult<StockRowViewModel> Result { get; set; } = new();
}

public class StockUpdateInput
{
    [Range(1, int.MaxValue)]
    public int VariantId { get; set; }

    [Range(0, 1000000)]
    public int StockQuantity { get; set; }

    [Range(0, 1000000)]
    public int LowStockThreshold { get; set; }

    public string? Filter { get; set; }
    public string? Search { get; set; }
    public int Page { get; set; } = 1;
}
