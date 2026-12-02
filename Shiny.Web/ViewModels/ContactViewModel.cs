using System.ComponentModel.DataAnnotations;

namespace Shiny.Web.ViewModels;

public class ContactViewModel
{
    [Display(Name = "Nom")]
    [Required(ErrorMessage = "Le nom est obligatoire.")]
    [StringLength(100, ErrorMessage = "100 caractères au maximum.")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Adresse e-mail")]
    [Required(ErrorMessage = "L'adresse e-mail est obligatoire.")]
    [EmailAddress(ErrorMessage = "Adresse e-mail non valide.")]
    [StringLength(256, ErrorMessage = "256 caractères au maximum.")]
    public string Email { get; set; } = string.Empty;

    [Display(Name = "Téléphone")]
    [RegularExpression(@"^\+?[0-9 ]{8,19}$", ErrorMessage = "Numéro non valide (au moins 8 chiffres).")]
    public string? PhoneNumber { get; set; }

    [Display(Name = "Sujet")]
    [Required(ErrorMessage = "Le sujet est obligatoire.")]
    [StringLength(150, ErrorMessage = "150 caractères au maximum.")]
    public string Subject { get; set; } = string.Empty;

    [Display(Name = "Message")]
    [Required(ErrorMessage = "Le message est obligatoire.")]
    [StringLength(2000, MinimumLength = 10, ErrorMessage = "Le message doit contenir entre 10 et 2000 caractères.")]
    public string Message { get; set; } = string.Empty;

    /// <summary>Jeton signé (heure d'affichage). Écrit à la main dans la vue, pas par asp-for.</summary>
    public string? FormToken { get; set; }

    /// <summary>Champ piège invisible : un humain le laisse vide, un robot le remplit.</summary>
    public string? Website { get; set; }
}
