using System.ComponentModel.DataAnnotations;
using Shiny.Web.Models.Entities;
using Shiny.Web.Services.Pricing;
using Shiny.Web.ViewModels.Promo;

namespace Shiny.Web.ViewModels.Pricing;

/// <summary>Formulaire administrateur d'une solde. La valeur est saisie en texte : « 20 » ou « 5,500 ».</summary>
public class DiscountFormViewModel : IValidatableObject
{
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Choisissez un produit.")]
    [Display(Name = "Produit")]
    public int ProductId { get; set; }

    [StringLength(100, ErrorMessage = "100 caractères au maximum.")]
    public string? Label { get; set; }

    [Display(Name = "Type de réduction")]
    public PromoDiscountType DiscountType { get; set; }

    [Required(ErrorMessage = "La valeur est obligatoire."), Display(Name = "Valeur")]
    public string? ValueText { get; set; }

    [Required(ErrorMessage = "La date de début est obligatoire."), Display(Name = "Début")]
    public DateOnly? StartDate { get; set; }

    [Required(ErrorMessage = "La date de fin est obligatoire."), Display(Name = "Fin")]
    public DateOnly? EndDate { get; set; }

    public bool IsActive { get; set; } = true;

    /// <summary>Prix normal du produit choisi : sert à refuser une réduction qui rendrait le prix nul (renseigné par le contrôleur).</summary>
    public decimal? ProductPrice { get; set; }

    public IReadOnlyList<DiscountProductOption> Products { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!PromoCodeFormViewModel.TryAmount(ValueText, out var value) || value <= 0)
        {
            yield return new("Saisissez une valeur supérieure à 0 (ex. 20 ou 5,500).", [nameof(ValueText)]);
        }
        else if (DiscountType == PromoDiscountType.Percentage && value > PriceRules.MaxPercentage)
        {
            yield return new($"Un pourcentage ne peut pas dépasser {PriceRules.MaxPercentage:0} (un produit n'est pas donné).", [nameof(ValueText)]);
        }
        else if (DiscountType == PromoDiscountType.FixedAmount && value > 999_999.999m)
        {
            yield return new("Valeur trop grande.", [nameof(ValueText)]);
        }

        if (StartDate is DateOnly start && EndDate is DateOnly end && end < start)
        {
            yield return new("La date de fin doit être égale ou postérieure à la date de début.", [nameof(EndDate)]);
        }
    }

    public decimal ParsedValue => PromoCodeFormViewModel.TryAmount(ValueText, out var v) ? decimal.Round(v, 3, MidpointRounding.AwayFromZero) : 0m;

    public void ApplyTo(ProductDiscount entity)
    {
        entity.ProductId = ProductId;
        entity.Label = string.IsNullOrWhiteSpace(Label) ? null : Label.Trim();
        entity.DiscountType = DiscountType;
        entity.DiscountValue = ParsedValue;
        entity.StartDate = StartDate!.Value;
        entity.EndDate = EndDate!.Value;
        entity.IsActive = IsActive;
    }

    public static DiscountFormViewModel From(ProductDiscount d) => new()
    {
        Id = d.Id,
        ProductId = d.ProductId,
        Label = d.Label,
        DiscountType = d.DiscountType,
        ValueText = Models.Money.Raw(d.DiscountValue),
        StartDate = d.StartDate,
        EndDate = d.EndDate,
        IsActive = d.IsActive
    };
}

public record DiscountProductOption(int Id, string Name, decimal Price);

public class DiscountRowViewModel
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public decimal ProductPrice { get; set; }
    public string? Label { get; set; }
    public string ValueLabel { get; set; } = string.Empty;
    public decimal SalePrice { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public bool IsActive { get; set; }
    public DiscountStatus Status { get; set; }
    public string StatusLabel => PriceRules.StatusLabel(Status);
}

public class DiscountListViewModel
{
    public IReadOnlyList<DiscountRowViewModel> Items { get; set; } = [];
    public string? Query { get; set; }
    public string? State { get; set; }
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; } = 1;
    public int TotalCount { get; set; }
}
