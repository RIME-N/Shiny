using System.ComponentModel.DataAnnotations;

namespace Shiny.Web.Models.Entities;

/// <summary>Teinte, couleur ou format d'un produit. Le stock est géré ici.</summary>
public class ProductVariant
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string VariantName { get; set; } = string.Empty;

    [StringLength(50)]
    public string? ColorName { get; set; }

    /// <summary>Code hexadécimal, ex. #B0003A.</summary>
    [StringLength(7), RegularExpression("^#[0-9A-Fa-f]{6}$")]
    public string? ColorCode { get; set; }

    [Required, StringLength(50)]
    public string Sku { get; set; } = string.Empty;

    /// <summary>Prix propre à la variante ; null = prix de base du produit.</summary>
    [Range(0, 999999.999)]
    public decimal? VariantPrice { get; set; }

    [Range(0, int.MaxValue)]
    public int StockQuantity { get; set; }

    [Range(0, int.MaxValue)]
    public int LowStockThreshold { get; set; } = 5;

    [StringLength(500)]
    public string? ImageUrl { get; set; }

    public bool IsActive { get; set; } = true;

    public int ProductId { get; set; }
    public Product? Product { get; set; }
}
