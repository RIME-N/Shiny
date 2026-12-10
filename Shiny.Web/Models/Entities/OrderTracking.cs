using System.ComponentModel.DataAnnotations;

namespace Shiny.Web.Models.Entities;

/// <summary>Une étape de la vie d'une commande (§ 15.12). La première ligne n'a pas d'ancien statut.</summary>
public class OrderStatusHistory
{
    public int Id { get; set; }

    public int OrderId { get; set; }
    public Order? Order { get; set; }

    public OrderStatus? OldStatus { get; set; }
    public OrderStatus NewStatus { get; set; }

    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Administrateur ou client à l'origine du changement ; null pour une action du système (création).</summary>
    public string? ChangedByUserId { get; set; }
    public ApplicationUser? ChangedByUser { get; set; }
}

/// <summary>Notification affichée dans l'espace client (§ 9.3, § 15.18).</summary>
public class Notification
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    public int? OrderId { get; set; }
    public Order? Order { get; set; }

    [Required, StringLength(120)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(500)]
    public string Message { get; set; } = string.Empty;

    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
