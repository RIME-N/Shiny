using System.ComponentModel.DataAnnotations;
using Shiny.Web.Models.Entities;
using Shiny.Web.Validation;

namespace Shiny.Web.ViewModels;

// Seuls les champs modifiables par l'utilisateur sont exposés : évite la surinjection (overposting).
// Les règles reprennent celles de RegisterViewModel pour rester cohérent avec l'inscription.
public class ProfileViewModel
{
    /// <summary>Lecture seule : réaffiché par le serveur, jamais lu depuis le formulaire.</summary>
    [Display(Name = "Adresse e-mail")]
    public string Email { get; set; } = string.Empty;

    /// <summary>Calculé par le serveur d'après le rôle. Un client doit garder les champs obligatoires de l'inscription.</summary>
    public bool IsClient { get; set; }

    [Display(Name = "Prénom")]
    [Required(ErrorMessage = "Le prénom est obligatoire.")]
    [StringLength(100, ErrorMessage = "100 caractères au maximum.")]
    public string FirstName { get; set; } = string.Empty;

    [Display(Name = "Nom")]
    [Required(ErrorMessage = "Le nom est obligatoire.")]
    [StringLength(100, ErrorMessage = "100 caractères au maximum.")]
    public string LastName { get; set; } = string.Empty;

    [Display(Name = "Téléphone")]
    [RegularExpression(@"^\+?[0-9 ]{8,19}$", ErrorMessage = "Numéro non valide (au moins 8 chiffres).")]
    public string? PhoneNumber { get; set; }

    [Display(Name = "Adresse")]
    [StringLength(250, ErrorMessage = "250 caractères au maximum.")]
    public string? ProfileAddress { get; set; }

    [Display(Name = "Ville")]
    [StringLength(100, ErrorMessage = "100 caractères au maximum.")]
    public string? City { get; set; }

    [Display(Name = "Gouvernorat")]
    [Governorate]
    public string? Region { get; set; }

    [Display(Name = "Date de naissance")]
    [DataType(DataType.Date)]
    [BirthDate]
    public DateOnly? DateOfBirth { get; set; }

    [Display(Name = "Sexe")]
    [EnumDataType(typeof(Gender), ErrorMessage = "Valeur non valide.")]
    public Gender? Gender { get; set; }
}
