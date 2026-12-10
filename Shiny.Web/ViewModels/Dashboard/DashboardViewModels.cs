using Shiny.Web.Models.Entities;

namespace Shiny.Web.ViewModels.Dashboard;

public sealed record LabelValue(string Label, decimal Value, string? Detail = null);

public class LowStockItemViewModel
{
    public int VariantId { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string VariantName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public int Threshold { get; set; }
    public bool IsOut => Quantity <= 0;
}

public class DashboardViewModel
{
    // Période affichée (jours de Tunisie, bornes comprises)
    public DateOnly From { get; set; }
    public DateOnly To { get; set; }
    public string? Preset { get; set; }

    // Compteurs généraux (toute la période de vie du site)
    public int ActiveProducts { get; set; }
    public int PendingOrders { get; set; }
    public int LowStockCount { get; set; }
    public int OutOfStockCount { get; set; }
    public int ClientCount { get; set; }

    // Sur la période
    public int NewClients { get; set; }
    public int OrdersCount { get; set; }
    public int DeliveredCount { get; set; }

    /// <summary>Chiffre d'affaires : commandes LIVRÉES seulement (frais de livraison compris, codes promo déduits).</summary>
    public decimal Revenue { get; set; }
    public decimal AverageBasket => DeliveredCount == 0 ? 0 : Revenue / DeliveredCount;

    public IReadOnlyList<LabelValue> RevenueSeries { get; set; } = [];
    public bool SeriesByMonth { get; set; }
    public IReadOnlyList<LabelValue> OrdersByStatus { get; set; } = [];
    public IReadOnlyList<LabelValue> TopProducts { get; set; } = [];
    public IReadOnlyList<LabelValue> Regions { get; set; } = [];
    public IReadOnlyList<LabelValue> AgeBands { get; set; } = [];
    public IReadOnlyList<LowStockItemViewModel> LowStock { get; set; } = [];
}
