using System.ComponentModel.DataAnnotations;

namespace Shiny.Web.Models.Entities;

public enum OrderStatus
{
    Pending = 0,
    Confirmed = 1,
    Preparing = 2,
    Shipping = 3,
    Delivered = 4,
    Cancelled = 5
}

public enum PaymentMethod
{
    /// <summary>Seul mode actif dans la première version (§ 8.3).</summary>
    CashOnDelivery = 0,

    /// <summary>Désactivé (TC13).</summary>
    Card = 1,

    /// <summary>Désactivé (TC13).</summary>
    Cheque = 2
}

public enum PaymentStatus
{
    /// <summary>À payer à la livraison.</summary>
    PayableOnDelivery = 0,
    PaidOnDelivery = 1,
    Cancelled = 2
}

/// <summary>Commande validée par un client (§ 15.9). Les montants sont figés au moment de la confirmation.</summary>
public class Order
{
    public int Id { get; set; }

    /// <summary>Numéro lisible et unique, ex. SH-261206-K7M2QX.</summary>
    [Required, StringLength(24)]
    public string OrderNumber { get; set; } = string.Empty;

    [Required]
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    public DateTime OrderDate { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.CashOnDelivery;
    public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.PayableOnDelivery;

    /// <summary>Somme des lignes au prix normal.</summary>
    public decimal Subtotal { get; set; }

    /// <summary>Économies dues aux soldes.</summary>
    public decimal ProductDiscountTotal { get; set; }

    /// <summary>Réduction du code promo.</summary>
    public decimal CouponDiscountTotal { get; set; }

    public decimal ShippingCost { get; set; }
    public decimal TotalAmount { get; set; }

    public int? PromoCodeId { get; set; }
    public PromoCode? PromoCode { get; set; }

    /// <summary>Le code tel qu'utilisé (conservé même si le code est modifié plus tard).</summary>
    [StringLength(30)]
    public string? PromoCodeSnapshot { get; set; }

    public OrderAddress? Address { get; set; }
    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
}

/// <summary>Ligne de commande : nom, variante et prix sont des instantanés (§ 15.10).</summary>
public class OrderItem
{
    public int Id { get; set; }

    public int OrderId { get; set; }
    public Order? Order { get; set; }

    public int ProductId { get; set; }
    public Product? Product { get; set; }

    public int ProductVariantId { get; set; }
    public ProductVariant? ProductVariant { get; set; }

    [Required, StringLength(150)]
    public string ProductNameSnapshot { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string VariantNameSnapshot { get; set; } = string.Empty;

    [StringLength(50)]
    public string? SkuSnapshot { get; set; }

    /// <summary>Prix normal d'une unité.</summary>
    public decimal RegularUnitPrice { get; set; }

    /// <summary>Prix réellement appliqué à une unité (soldé s'il y avait une solde).</summary>
    public decimal UnitPrice { get; set; }

    public int Quantity { get; set; }

    /// <summary>Économie de solde sur toute la ligne.</summary>
    public decimal DiscountAmount { get; set; }

    /// <summary>UnitPrice x Quantity.</summary>
    public decimal LineTotal { get; set; }
}

/// <summary>Adresse de livraison de CETTE commande, indépendante du profil (§ 8.1, TC12).</summary>
public class OrderAddress
{
    public int Id { get; set; }

    public int OrderId { get; set; }
    public Order? Order { get; set; }

    [Required, StringLength(100)]
    public string RecipientFirstName { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string RecipientLastName { get; set; } = string.Empty;

    [Required, StringLength(30)]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required, StringLength(250)]
    public string AddressLine { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string City { get; set; } = string.Empty;

    /// <summary>Gouvernorat.</summary>
    [Required, StringLength(100)]
    public string Region { get; set; } = string.Empty;

    [StringLength(300)]
    public string? AdditionalInformation { get; set; }
}
