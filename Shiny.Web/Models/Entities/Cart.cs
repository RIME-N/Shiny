namespace Shiny.Web.Models.Entities;

/// <summary>Panier d'un client connecté : un seul panier par compte, conservé entre les connexions.</summary>
public class Cart
{
    public int Id { get; set; }

    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<CartItem> Items { get; set; } = new List<CartItem>();
}
