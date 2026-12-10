using Shiny.Web.Models.Entities;

namespace Shiny.Web.ViewModels.Contact;

public class ContactRowViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public ContactStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool FromCustomer { get; set; }
}

public class ContactListViewModel
{
    public IReadOnlyList<ContactRowViewModel> Items { get; set; } = [];
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; } = 1;
    public int TotalCount { get; set; }
    public string? Query { get; set; }
    public ContactStatus? Status { get; set; }

    // Compteurs affichés sur les onglets
    public int NewCount { get; set; }
    public int InProgressCount { get; set; }
    public int HandledCount { get; set; }
}

public class ContactDetailsViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public ContactStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }

    /// <summary>Compte client de l'expéditeur, si le message a été envoyé connecté.</summary>
    public string? CustomerId { get; set; }
}

public static class ContactLabels
{
    public static string Label(ContactStatus status) => status switch
    {
        ContactStatus.New => "Nouveau",
        ContactStatus.InProgress => "En cours",
        ContactStatus.Handled => "Traité",
        _ => string.Empty
    };

    public static string BadgeClass(ContactStatus status) => status switch
    {
        ContactStatus.New => "shiny-status-pending",
        ContactStatus.InProgress => "shiny-status-progress",
        ContactStatus.Handled => "shiny-status-done",
        _ => "shiny-status-pending"
    };
}
