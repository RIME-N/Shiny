using System.ComponentModel.DataAnnotations;

namespace Shiny.Web.Models.Entities;

/// <summary>Message envoyé depuis la page Contact. Lu par l'administrateur dans sa boîte de réception.</summary>
public class ContactMessage
{
    public int Id { get; set; }

    /// <summary>Renseigné seulement si l'expéditeur était connecté. Reste null pour un visiteur.</summary>
    public string? UserId { get; set; }
    public ApplicationUser? User { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [StringLength(20)]
    public string? PhoneNumber { get; set; }

    [Required, StringLength(150)]
    public string Subject { get; set; } = string.Empty;

    [Required, StringLength(4000)]
    public string Message { get; set; } = string.Empty;

    public ContactStatus Status { get; set; } = ContactStatus.New;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
