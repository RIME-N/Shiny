using System.ComponentModel.DataAnnotations;

namespace Shiny.Web.Models.Entities;

/// <summary>
/// Avis d'un client sur un produit (§ 10). Un seul avis par client et par produit, modifiable ;
/// seuls les clients dont une commande contenant le produit a été livrée peuvent noter.
/// </summary>
public class Review
{
    public int Id { get; set; }

    public int ProductId { get; set; }
    public Product? Product { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    /// <summary>Note de 1 à 5.</summary>
    public int Rating { get; set; }

    [StringLength(1000)]
    public string? Comment { get; set; }

    /// <summary>Faux = masqué par la modération : n'apparaît plus et ne compte plus dans la moyenne.</summary>
    public bool IsVisible { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
