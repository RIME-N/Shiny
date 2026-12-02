using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Shiny.Web.Binding;

namespace Shiny.Web.ViewModels.Admin;

public class VariantFormViewModel
{
    public int Id { get; set; }

    public int ProductId { get; set; }

    [BindNever]
    public string ProductName { get; set; } = string.Empty;

    [BindNever]
    public decimal ProductBasePrice { get; set; }

    [Required(ErrorMessage = "Le nom de la variante est obligatoire.")]
    [StringLength(100, ErrorMessage = "Le nom ne doit pas dépasser 100 caractères.")]
    [Display(Name = "Nom de la variante")]
    public string VariantName { get; set; } = string.Empty;

    [StringLength(50, ErrorMessage = "Le nom de la couleur ne doit pas dépasser 50 caractères.")]
    [Display(Name = "Couleur / teinte")]
    public string? ColorName { get; set; }

    [StringLength(7)]
    [RegularExpression("^#[0-9A-Fa-f]{6}$", ErrorMessage = "Code couleur invalide : format #RRGGBB (ex. #B0003A).")]
    [Display(Name = "Code couleur")]
    public string? ColorCode { get; set; }

    [Required(ErrorMessage = "Le SKU est obligatoire.")]
    [StringLength(50, ErrorMessage = "Le SKU ne doit pas dépasser 50 caractères.")]
    [Display(Name = "SKU (référence unique)")]
    public string Sku { get; set; } = string.Empty;

    /// <summary>Vide = prix de base du produit.</summary>
    [ModelBinder(typeof(InvariantDecimalModelBinder))]
    [Range(0.0, 999999.999, ErrorMessage = "Le prix doit être compris entre 0 et 999999,999 DT.")]
    [Display(Name = "Prix propre à la variante (DT)")]
    public decimal? VariantPrice { get; set; }

    [Range(0, 1000000, ErrorMessage = "Le stock doit être compris entre 0 et 1 000 000.")]
    [Display(Name = "Stock")]
    public int StockQuantity { get; set; }

    [Range(0, 1000000, ErrorMessage = "Le seuil doit être compris entre 0 et 1 000 000.")]
    [Display(Name = "Seuil de stock faible")]
    public int LowStockThreshold { get; set; } = 5;

    [Display(Name = "Variante active")]
    public bool IsActive { get; set; } = true;

    [Display(Name = "Image de la variante")]
    public IFormFile? Image { get; set; }

    [Display(Name = "Supprimer l'image actuelle")]
    public bool RemoveImage { get; set; }

    /// <summary>Image actuelle, relue en base (jamais prise dans le formulaire).</summary>
    [BindNever]
    public string? ImageUrl { get; set; }
}
