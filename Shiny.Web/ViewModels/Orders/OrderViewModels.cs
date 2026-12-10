using Shiny.Web.Models.Entities;
using Shiny.Web.Services.Orders;

namespace Shiny.Web.ViewModels.Orders;

public class OrderRowViewModel
{
    public int Id { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public DateTime OrderDate { get; set; }
    public OrderStatus Status { get; set; }
    public decimal TotalAmount { get; set; }
    public int ItemCount { get; set; }

    /// <summary>Administration : nom du client.</summary>
    public string? CustomerName { get; set; }
    public string? Region { get; set; }

    public string StatusLabel => OrderRules.Label(Status);
    public string StatusClass => OrderRules.BadgeClass(Status);
}

public class OrderListViewModel
{
    public IReadOnlyList<OrderRowViewModel> Items { get; set; } = [];
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; } = 1;
    public int TotalCount { get; set; }

    // Filtres (administration)
    public string? Query { get; set; }
    public OrderStatus? Status { get; set; }
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
}

public class OrderLineViewModel
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string VariantName { get; set; } = string.Empty;
    public decimal RegularUnitPrice { get; set; }
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal LineTotal { get; set; }
    public string ImageUrl { get; set; } = string.Empty;

    /// <summary>Partie 7 : le client peut noter ce produit (commande livrée, pas encore noté).</summary>
    public bool CanReview { get; set; }
    public bool HasReview { get; set; }
}

public class OrderHistoryEntryViewModel
{
    public OrderStatus? OldStatus { get; set; }
    public OrderStatus NewStatus { get; set; }
    public DateTime ChangedAt { get; set; }
    public string? ChangedBy { get; set; }
    public string NewStatusLabel => OrderRules.Label(NewStatus);
}

public class OrderDetailsViewModel
{
    public int Id { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public DateTime OrderDate { get; set; }
    public OrderStatus Status { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public PaymentStatus PaymentStatus { get; set; }
    public AmountsViewModel Amounts { get; set; } = new(0, 0, 0, null, 0, 0);

    public string RecipientName { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string AddressLine { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string Region { get; set; } = string.Empty;
    public string? AdditionalInformation { get; set; }

    /// <summary>Administration : coordonnées du compte.</summary>
    public string? CustomerName { get; set; }
    public string? CustomerEmail { get; set; }
    public string? CustomerId { get; set; }

    public IReadOnlyList<OrderLineViewModel> Lines { get; set; } = [];
    public IReadOnlyList<OrderHistoryEntryViewModel> History { get; set; } = [];

    public string StatusLabel => OrderRules.Label(Status);
    public string StatusClass => OrderRules.BadgeClass(Status);
    public string PaymentMethodLabel => OrderRules.Label(PaymentMethod);
    public string PaymentStatusLabel => OrderRules.Label(PaymentStatus);
    public bool CanClientCancel => OrderRules.CanClientCancel(Status);
    public IReadOnlyList<OrderStatus> NextStatuses => OrderRules.NextStatuses(Status);
}

public class NotificationViewModel
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? OrderNumber { get; set; }
}

public class NotificationListViewModel
{
    public IReadOnlyList<NotificationViewModel> Items { get; set; } = [];
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; } = 1;
    public int UnreadCount { get; set; }
}
