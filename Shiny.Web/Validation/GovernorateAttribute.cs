using System.ComponentModel.DataAnnotations;
using Shiny.Web.Models;

namespace Shiny.Web.Validation;

/// <summary>La valeur doit faire partie de la liste des gouvernorats (vérification serveur).</summary>
public sealed class GovernorateAttribute : ValidationAttribute
{
    public GovernorateAttribute() : base("Choisissez un gouvernorat dans la liste.")
    {
    }

    public override bool IsValid(object? value)
        => value is null || value is string name && Governorates.All.Contains(name);
}
