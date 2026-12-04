namespace Shiny.Web.Models.Entities;

/// <summary>Produit mis en favori par un client connecté. Un même produit ne peut apparaître qu'une fois par client.</summary>
public class Favorite
{
    public int Id { get; set; }

    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    public int ProductId { get; set; }
    public Product? Product { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
