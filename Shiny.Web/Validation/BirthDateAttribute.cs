using System.ComponentModel.DataAnnotations;

namespace Shiny.Web.Validation;

/// <summary>Date de naissance ni future, ni antérieure à 1900. Une valeur vide est acceptée.</summary>
public sealed class BirthDateAttribute : ValidationAttribute
{
    public BirthDateAttribute() : base("Date de naissance non valide.")
    {
    }

    public override bool IsValid(object? value)
        => value is null
           || value is DateOnly date
           && date >= new DateOnly(1900, 1, 1)
           && date <= DateOnly.FromDateTime(DateTime.Today);
}
