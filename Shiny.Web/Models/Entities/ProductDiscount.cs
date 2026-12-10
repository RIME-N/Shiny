using System.ComponentModel.DataAnnotations;

namespace Shiny.Web.Models.Entities;

/// <summary>
/// Solde appliqué à un produit pendant une période (cahier des charges, § 7.1 et 15.6).
/// La réduction vaut pour toutes les variantes du produit. Une seule solde active à la fois par produit
/// (les chevauchements sont refusés par l'administration).
/// </summary>
public class ProductDiscount
{
    public int Id { get; set; }

    public int ProductId { get; set; }
    public Product? Product { get; set; }

    /// <summary>Nom affiché dans l'administration, ex. « Soldes d'hiver ». Facultatif.</summary>
    [StringLength(100)]
    public string? Label { get; set; }

    /// <summary>Pourcentage (1 à 99) ou montant fixe en dinars retiré du prix de chaque unité.</summary>
    public PromoDiscountType DiscountType { get; set; }

    public decimal DiscountValue { get; set; }

    /// <summary>Premier jour de la solde (heure de Tunisie).</summary>
    public DateOnly StartDate { get; set; }

    /// <summary>Dernier jour de la solde, inclus.</summary>
    public DateOnly EndDate { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
