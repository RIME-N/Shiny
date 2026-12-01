using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace Shiny.Web.Models.Entities;

/// <summary>
/// Compte SHINY (client ou administrateur). L'e-mail, le téléphone et le hash
/// du mot de passe sont déjà fournis par <see cref="IdentityUser"/>.
/// </summary>
public class ApplicationUser : IdentityUser
{
    [Required, StringLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string LastName { get; set; } = string.Empty;

    // Obligatoires à l'inscription d'un client, facultatifs pour l'administrateur.
    [StringLength(250)]
    public string? ProfileAddress { get; set; }

    [StringLength(100)]
    public string? City { get; set; }

    [StringLength(100)]
    public string? Region { get; set; }

    /// <summary>Facultative. Sert uniquement aux statistiques par tranche d'âge.</summary>
    public DateOnly? DateOfBirth { get; set; }

    /// <summary>Facultatif.</summary>
    public Gender? Gender { get; set; }

    /// <summary>Un compte désactivé ne peut plus se connecter.</summary>
    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
