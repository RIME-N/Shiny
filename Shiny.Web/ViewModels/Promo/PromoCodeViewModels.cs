using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Shiny.Web.Models.Entities;
using Shiny.Web.Services.Promo;

namespace Shiny.Web.ViewModels.Promo;

/// <summary>
/// Formulaire administrateur d'un code promo. Les montants sont saisis en texte et lus avec le point OU la virgule :
/// le résultat ne dépend donc pas de la langue de Windows.
/// </summary>
public class PromoCodeFormViewModel : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le code est obligatoire."), Display(Name = "Code")]
    [StringLength(30, MinimumLength = 3, ErrorMessage = "Le code doit contenir entre 3 et 30 caractères.")]
    [RegularExpression("^[A-Za-z0-9_-]+$", ErrorMessage = "Lettres, chiffres, tiret et tiret bas uniquement.")]
    public string Code { get; set; } = string.Empty;

    [StringLength(200, ErrorMessage = "200 caractères au maximum.")]
    public string? Description { get; set; }

    [Display(Name = "Type de réduction")]
    public PromoDiscountType DiscountType { get; set; }

    [Required(ErrorMessage = "La valeur est obligatoire."), Display(Name = "Valeur")]
    public string? ValueText { get; set; }

    [Display(Name = "Montant minimum")]
    public string? MinimumText { get; set; }

    [Required(ErrorMessage = "La date de début est obligatoire."), Display(Name = "Début")]
    public DateOnly? StartDate { get; set; }

    [Required(ErrorMessage = "La date de fin est obligatoire."), Display(Name = "Fin")]
    public DateOnly? EndDate { get; set; }

    [Range(1, 1_000_000, ErrorMessage = "Au moins 1 utilisation.")]
    public int? GlobalUsageLimit { get; set; }

    [Range(1, 1_000, ErrorMessage = "Au moins 1 utilisation.")]
    public int? PerUserUsageLimit { get; set; }

    public bool IsActive { get; set; } = true;
    public bool CanCombineWithProductDiscounts { get; set; }

    /// <summary>Utilisations déjà enregistrées (affichage en modification).</summary>
    public int UsageCount { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!TryParseAmount(ValueText, out var value) || value <= 0)
        {
            yield return new("Saisissez une valeur supérieure à 0 (ex. 10 ou 5,500).", [nameof(ValueText)]);
        }
        else if (DiscountType == PromoDiscountType.Percentage && value > 100)
        {
            yield return new("Un pourcentage ne peut pas dépasser 100.", [nameof(ValueText)]);
        }
        else if (value > 999_999.999m)
        {
            yield return new("Valeur trop grande.", [nameof(ValueText)]);
        }

        if (!string.IsNullOrWhiteSpace(MinimumText) && (!TryParseAmount(MinimumText, out var min) || min < 0 || min > 999_999.999m))
        {
            yield return new("Saisissez un montant positif (ex. 30 ou 29,900), ou laissez vide.", [nameof(MinimumText)]);
        }

        if (StartDate is DateOnly start && EndDate is DateOnly end && end < start)
        {
            yield return new("La date de fin doit être égale ou postérieure à la date de début.", [nameof(EndDate)]);
        }
    }

    /// <summary>Applique les valeurs (déjà validées) à l'entité. Le code est enregistré en majuscules.</summary>
    public void ApplyTo(PromoCode entity)
    {
        TryParseAmount(ValueText, out var value);
        entity.Code = PromoRules.Normalize(Code);
        entity.Description = string.IsNullOrWhiteSpace(Description) ? null : Description.Trim();
        entity.DiscountType = DiscountType;
        entity.DiscountValue = decimal.Round(value, 3, MidpointRounding.AwayFromZero);
        entity.MinimumOrderAmount = TryParseAmount(MinimumText, out var min) ? decimal.Round(min, 3, MidpointRounding.AwayFromZero) : null;
        entity.StartDate = StartDate!.Value;
        entity.EndDate = EndDate!.Value;
        entity.GlobalUsageLimit = GlobalUsageLimit;
        entity.PerUserUsageLimit = PerUserUsageLimit;
        entity.IsActive = IsActive;
        entity.CanCombineWithProductDiscounts = CanCombineWithProductDiscounts;
    }

    public static PromoCodeFormViewModel From(PromoCode p) => new()
    {
        Id = p.Id,
        Code = p.Code,
        Description = p.Description,
        DiscountType = p.DiscountType,
        ValueText = Models.Money.Raw(p.DiscountValue),
        MinimumText = p.MinimumOrderAmount is decimal m ? Models.Money.Raw(m) : null,
        StartDate = p.StartDate,
        EndDate = p.EndDate,
        GlobalUsageLimit = p.GlobalUsageLimit,
        PerUserUsageLimit = p.PerUserUsageLimit,
        IsActive = p.IsActive,
        CanCombineWithProductDiscounts = p.CanCombineWithProductDiscounts,
        UsageCount = p.UsageCount
    };

    /// <summary>Même lecture que <see cref="TryParseAmount"/> (point ou virgule), utilisable par les autres formulaires.</summary>
    public static bool TryAmount(string? text, out decimal value) => TryParseAmount(text, out value);

    public static bool TryParseAmount(string? text, out decimal value)
    {
        value = 0m;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var normalized = text.Trim().Replace(" ", "").Replace(',', '.');
        return decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.InvariantCulture, out value);
    }
}

public class PromoCodeRowViewModel
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string ValueLabel { get; set; } = string.Empty;
    public decimal? MinimumOrderAmount { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public int UsageCount { get; set; }
    public int? GlobalUsageLimit { get; set; }
    public int? PerUserUsageLimit { get; set; }
    public bool IsActive { get; set; }
    public bool CanCombine { get; set; }
    public PromoStatus Status { get; set; }
    public string StatusLabel => PromoRules.StatusLabel(Status);
}

public class PromoCodeListViewModel
{
    public IReadOnlyList<PromoCodeRowViewModel> Items { get; set; } = [];
    public string? Query { get; set; }
    public string? State { get; set; }
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; } = 1;
    public int TotalCount { get; set; }
}
