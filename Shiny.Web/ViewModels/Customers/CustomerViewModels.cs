using Shiny.Web.Models.Entities;
using Shiny.Web.ViewModels.Orders;

namespace Shiny.Web.ViewModels.Customers;

public class CustomerRowViewModel
{
    public string Id { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Region { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsActive { get; set; }
    public int OrderCount { get; set; }

    /// <summary>Somme des commandes livrées seulement.</summary>
    public decimal TotalSpent { get; set; }
}

public class CustomerListViewModel
{
    public IReadOnlyList<CustomerRowViewModel> Items { get; set; } = [];
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; } = 1;
    public int TotalCount { get; set; }
    public string? Query { get; set; }

    /// <summary>« active », « inactive » ou vide (tous).</summary>
    public string? State { get; set; }
}

public class CustomerDetailsViewModel
{
    public string Id { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? Region { get; set; }
    public Gender? Gender { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsActive { get; set; }
    public bool IsCurrentAdmin { get; set; }

    public int OrderCount { get; set; }
    public int DeliveredCount { get; set; }
    public decimal TotalSpent { get; set; }
    public IReadOnlyList<OrderRowViewModel> Orders { get; set; } = [];
}
