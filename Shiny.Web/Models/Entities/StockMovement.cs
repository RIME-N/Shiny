using System.ComponentModel.DataAnnotations;

namespace Shiny.Web.Models.Entities;

// Valeurs enregistrées en base : ne pas les renuméroter.
public enum StockMovementReason
{
    /// <summary>Stock saisi à la création d'une variante ou d'un produit.</summary>
    InitialStock = 0,

    /// <summary>Correction faite par un administrateur (page Stocks ou fiche variante).</summary>
    ManualAdjustment = 1,

    /// <summary>Commande validée par un client : le stock diminue.</summary>
    OrderPlaced = 2,

    /// <summary>Commande annulée avant livraison : le stock est remis.</summary>
    OrderCancelled = 3
}

/// <summary>Une variation du stock d'une variante (§ 15.14). Jamais modifiée ni supprimée : c'est un journal.</summary>
public class StockMovement
{
    public int Id { get; set; }

    public int ProductVariantId { get; set; }
    public ProductVariant? ProductVariant { get; set; }

    /// <summary>Négatif = sortie, positif = entrée.</summary>
    public int Delta { get; set; }

    public StockMovementReason Reason { get; set; }

    public int? OrderId { get; set; }
    public Order? Order { get; set; }

    /// <summary>Administrateur ou client à l'origine du mouvement.</summary>
    public string? UserId { get; set; }
    public ApplicationUser? User { get; set; }

    [StringLength(200)]
    public string? Note { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
