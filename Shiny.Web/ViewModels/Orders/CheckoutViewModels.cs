using System.ComponentModel.DataAnnotations;
using Shiny.Web.Models.Entities;
using Shiny.Web.ViewModels.Carts;

namespace Shiny.Web.ViewModels.Orders;

/// <summary>Formulaire de livraison : seules les informations de livraison et le mode de paiement sont envoyés par le navigateur.</summary>
public class CheckoutFormViewModel
{
    [Required(ErrorMessage = "Le prénom est obligatoire."), StringLength(100, ErrorMessage = "100 caractères au maximum.")]
    [Display(Name = "Prénom")]
    public string RecipientFirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le nom est obligatoire."), StringLength(100, ErrorMessage = "100 caractères au maximum.")]
    [Display(Name = "Nom")]
    public string RecipientLastName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le téléphone est obligatoire."), StringLength(30, ErrorMessage = "30 caractères au maximum.")]
    [RegularExpression(@"^[0-9+\s().-]{8,30}$", ErrorMessage = "Numéro de téléphone invalide (8 chiffres minimum).")]
    [Display(Name = "Téléphone")]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "L'adresse est obligatoire."), StringLength(250, ErrorMessage = "250 caractères au maximum.")]
    [Display(Name = "Adresse")]
    public string AddressLine { get; set; } = string.Empty;

    [Required(ErrorMessage = "La ville est obligatoire."), StringLength(100, ErrorMessage = "100 caractères au maximum.")]
    [Display(Name = "Ville")]
    public string City { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le gouvernorat est obligatoire."), StringLength(100)]
    [Display(Name = "Gouvernorat")]
    public string Region { get; set; } = string.Empty;

    [StringLength(300, ErrorMessage = "300 caractères au maximum.")]
    [Display(Name = "Informations complémentaires")]
    public string? AdditionalInformation { get; set; }

    /// <summary>Mode de paiement choisi : seul « paiement à la livraison » est accepté (TC13).</summary>
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.CashOnDelivery;
}

public class CheckoutPageViewModel
{
    public CheckoutFormViewModel Form { get; set; } = new();
    public CartViewModel Cart { get; set; } = new();
}

public enum CheckoutOutcome
{
    Created,
    CartEmpty,
    CartHasIssues,
    PaymentUnavailable,
    StockChanged,
    PromoNoLongerValid,
    Failed
}

public sealed record CheckoutResult(CheckoutOutcome Outcome, string? OrderNumber = null, string? Message = null)
{
    public bool Succeeded => Outcome == CheckoutOutcome.Created;
}

/// <summary>Page de confirmation (§ 8.5).</summary>
public class OrderConfirmationViewModel
{
    public string OrderNumber { get; set; } = string.Empty;
    public DateTime OrderDate { get; set; }
    public decimal TotalAmount { get; set; }
    public string PaymentLabel { get; set; } = string.Empty;
    public string RecipientName { get; set; } = string.Empty;
    public string AddressText { get; set; } = string.Empty;
}

/// <summary>Bloc de montants partagé (validation, confirmation, détail d'une commande).</summary>
public sealed record AmountsViewModel(
    decimal Subtotal, decimal ProductDiscount, decimal CouponDiscount, string? CouponCode, decimal Shipping, decimal Total);
