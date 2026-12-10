using System.ComponentModel.DataAnnotations;

namespace Shiny.Web.Models.Entities;

public class Product
{
    public int Id { get; set; }

    [Required, StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [StringLength(300)]
    public string? ShortDescription { get; set; }

    [Required, StringLength(4000)]
    public string Description { get; set; } = string.Empty;

    /// <summary>Prix normal en dinars tunisiens (3 décimales).</summary>
    [Range(0, 999999.999)]
    public decimal BasePrice { get; set; }

    [StringLength(500)]
    public string? MainImageUrl { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    public int CategoryId { get; set; }
    public Category? Category { get; set; }

    public ICollection<ProductImage> Images { get; set; } = new List<ProductImage>();
    public ICollection<ProductVariant> Variants { get; set; } = new List<ProductVariant>();

    // Partie 5, lot A : soldes (historique complet ; la solde en cours est choisie par le PriceService).
    public ICollection<ProductDiscount> Discounts { get; set; } = new List<ProductDiscount>();
}
