using System.ComponentModel.DataAnnotations;

namespace Shiny.Web.Models.Entities;

/// <summary>Statut de traitement d'un message de contact. Valeurs enregistrées en base : ne pas les renuméroter.</summary>
public enum ContactStatus
{
    [Display(Name = "Nouveau")]
    New = 0,

    [Display(Name = "En cours")]
    InProgress = 1,

    [Display(Name = "Traité")]
    Handled = 2
}
