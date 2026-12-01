using System.ComponentModel.DataAnnotations;

namespace Shiny.Web.Models.Entities;

// Valeurs enregistrées en base : ne pas les renuméroter.
public enum Gender
{
    [Display(Name = "Femme")]
    Female = 1,

    [Display(Name = "Homme")]
    Male = 2
}
