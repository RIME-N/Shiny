namespace Shiny.Web.Models.Entities;

/// <summary>Une utilisation d'un code promo par un client (une ligne par commande, créée par la partie 6).</summary>
public class PromoCodeUsage
{
    public int Id { get; set; }

    public int PromoCodeId { get; set; }
    public PromoCode? PromoCode { get; set; }

    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    /// <summary>Numéro interne de la commande (sans clé étrangère tant que la table Orders n'existe pas).</summary>
    public int? OrderId { get; set; }

    /// <summary>Réduction réellement accordée.</summary>
    public decimal DiscountAmount { get; set; }

    public DateTime UsedAt { get; set; } = DateTime.UtcNow;
}
