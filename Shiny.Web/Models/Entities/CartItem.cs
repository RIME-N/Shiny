using System.ComponentModel.DataAnnotations;

namespace Shiny.Web.Models.Entities;

/// <summary>
/// Ligne de panier : une variante précise et une quantité.
/// Aucun prix n'est stocké ici : il est recalculé à chaque affichage ; le prix définitif est figé dans la commande (partie 6).
/// </summary>
public class CartItem
{
    public int Id { get; set; }

    public int CartId { get; set; }
    public Cart? Cart { get; set; }

    public int ProductVariantId { get; set; }
    public ProductVariant? ProductVariant { get; set; }

    [Range(1, int.MaxValue)]
    public int Quantity { get; set; }

    public DateTime AddedAt { get; set; } = DateTime.UtcNow;
}
