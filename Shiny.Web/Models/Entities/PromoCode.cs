using System.ComponentModel.DataAnnotations;

namespace Shiny.Web.Models.Entities;

/// <summary>Code promotionnel créé par l'administration (cahier des charges, § 7.3 et 15.13).</summary>
public class PromoCode
{
    public int Id { get; set; }

    /// <summary>Code saisi par le client, toujours en MAJUSCULES, unique.</summary>
    [Required, StringLength(30)]
    public string Code { get; set; } = string.Empty;

    [StringLength(200)]
    public string? Description { get; set; }

    public PromoDiscountType DiscountType { get; set; }

    /// <summary>Pourcentage (1 à 100) ou montant en dinars (3 décimales) selon <see cref="DiscountType"/>.</summary>
    public decimal DiscountValue { get; set; }

    /// <summary>Montant minimum des articles pour utiliser le code ; null = aucun minimum.</summary>
    public decimal? MinimumOrderAmount { get; set; }

    /// <summary>Premier jour de validité (heure de Tunisie).</summary>
    public DateOnly StartDate { get; set; }

    /// <summary>Dernier jour de validité, inclus.</summary>
    public DateOnly EndDate { get; set; }

    /// <summary>Nombre maximal d'utilisations pour tous les clients ; null = illimité.</summary>
    public int? GlobalUsageLimit { get; set; }

    /// <summary>Nombre maximal d'utilisations par client ; null = illimité.</summary>
    public int? PerUserUsageLimit { get; set; }

    /// <summary>Utilisations enregistrées (incrémenté à la création d'une commande, partie 6).</summary>
    public int UsageCount { get; set; }

    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Règle de cumul : false (défaut) = le code est refusé si le panier contient déjà une réduction produit (soldes).
    /// </summary>
    public bool CanCombineWithProductDiscounts { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
