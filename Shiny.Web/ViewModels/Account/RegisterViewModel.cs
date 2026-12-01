using System.ComponentModel.DataAnnotations;
using Shiny.Web.Models.Entities;
using Shiny.Web.Validation;

namespace Shiny.Web.ViewModels;

public class RegisterViewModel
{
    [Display(Name = "Prénom")]
    [Required(ErrorMessage = "Le prénom est obligatoire.")]
    [StringLength(100, ErrorMessage = "100 caractères au maximum.")]
    public string FirstName { get; set; } = string.Empty;

    [Display(Name = "Nom")]
    [Required(ErrorMessage = "Le nom est obligatoire.")]
    [StringLength(100, ErrorMessage = "100 caractères au maximum.")]
    public string LastName { get; set; } = string.Empty;

    [Display(Name = "Adresse e-mail")]
    [Required(ErrorMessage = "L'adresse e-mail est obligatoire.")]
    [EmailAddress(ErrorMessage = "Adresse e-mail non valide.")]
    [StringLength(256, ErrorMessage = "256 caractères au maximum.")]
    public string Email { get; set; } = string.Empty;

    [Display(Name = "Mot de passe")]
    [Required(ErrorMessage = "Le mot de passe est obligatoire.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Entre 8 et 100 caractères.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Confirmation du mot de passe")]
    [Required(ErrorMessage = "Confirmez le mot de passe.")]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Les deux mots de passe sont différents.")]
    public string ConfirmPassword { get; set; } = string.Empty;

    [Display(Name = "Téléphone")]
    [Required(ErrorMessage = "Le numéro de téléphone est obligatoire.")]
    [RegularExpression(@"^\+?[0-9 ]{8,19}$", ErrorMessage = "Numéro non valide (au moins 8 chiffres).")]
    public string PhoneNumber { get; set; } = string.Empty;

    [Display(Name = "Adresse")]
    [Required(ErrorMessage = "L'adresse est obligatoire.")]
    [StringLength(250, ErrorMessage = "250 caractères au maximum.")]
    public string ProfileAddress { get; set; } = string.Empty;

    [Display(Name = "Ville")]
    [Required(ErrorMessage = "La ville est obligatoire.")]
    [StringLength(100, ErrorMessage = "100 caractères au maximum.")]
    public string City { get; set; } = string.Empty;

    [Display(Name = "Gouvernorat")]
    [Required(ErrorMessage = "Le gouvernorat est obligatoire.")]
    [Governorate]
    public string Region { get; set; } = string.Empty;

    [Display(Name = "Date de naissance")]
    [DataType(DataType.Date)]
    [BirthDate]
    public DateOnly? DateOfBirth { get; set; }

    [Display(Name = "Sexe")]
    [EnumDataType(typeof(Gender), ErrorMessage = "Valeur non valide.")]
    public Gender? Gender { get; set; }
}
