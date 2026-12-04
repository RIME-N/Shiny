namespace Shiny.Web.Models.Entities;

/// <summary>Code promo appliqué au panier d'un client. Un seul code à la fois par client.</summary>
public class CartPromo
{
    public int Id { get; set; }

    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    public int PromoCodeId { get; set; }
    public PromoCode? PromoCode { get; set; }

    public DateTime AppliedAt { get; set; } = DateTime.UtcNow;
}
