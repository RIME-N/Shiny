using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;
using Shiny.Web.Binding;

namespace Shiny.Web.ViewModels.Admin;

public class ProductListQuery
{
    public string? Search { get; set; }
    public int? CategoryId { get; set; }

    /// <summary>all, active ou inactive.</summary>
    public string? Status { get; set; }

    public int Page { get; set; } = 1;
}

public class ProductListItemViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public decimal BasePrice { get; set; }
    public bool IsActive { get; set; }
    public string? MainImageUrl { get; set; }
    public int VariantCount { get; set; }
    public int ActiveVariantCount { get; set; }
    public int TotalStock { get; set; }
}

public class ProductListViewModel
{
    public string? Search { get; set; }
    public int? CategoryId { get; set; }
    public string Status { get; set; } = "all";
    public AdminPagedResult<ProductListItemViewModel> Result { get; set; } = new();
    public List<CategoryOptionViewModel> Categories { get; set; } = [];
}

/// <summary>Champs communs à la création et à la modification d'un produit.</summary>
public class ProductFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le nom du produit est obligatoire.")]
    [StringLength(150, ErrorMessage = "Le nom ne doit pas dépasser 150 caractères.")]
    [Display(Name = "Nom du produit")]
    public string Name { get; set; } = string.Empty;

    [StringLength(300, ErrorMessage = "La description courte ne doit pas dépasser 300 caractères.")]
    [Display(Name = "Description courte")]
    public string? ShortDescription { get; set; }

    [Required(ErrorMessage = "La description détaillée est obligatoire.")]
    [StringLength(4000, ErrorMessage = "La description ne doit pas dépasser 4000 caractères.")]
    [Display(Name = "Description détaillée")]
    public string Description { get; set; } = string.Empty;

    [ModelBinder(typeof(InvariantDecimalModelBinder))]
    [Range(0.0, 999999.999, ErrorMessage = "Le prix doit être compris entre 0 et 999999,999 DT.")]
    [Display(Name = "Prix normal (DT)")]
    public decimal BasePrice { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Choisissez une catégorie.")]
    [Display(Name = "Catégorie")]
    public int CategoryId { get; set; }

    [Display(Name = "Produit actif (visible au catalogue)")]
    public bool IsActive { get; set; } = true;

    [Display(Name = "Image principale")]
    public IFormFile? MainImage { get; set; }

    /// <summary>Image actuelle, relue en base (jamais prise dans le formulaire).</summary>
    [BindNever]
    public string? MainImageUrl { get; set; }

    [BindNever, ValidateNever]
    public List<SelectListItem> Categories { get; set; } = [];
}

/// <summary>Création : le produit reçoit obligatoirement une première variante (le stock est géré par variante).</summary>
public class ProductCreateViewModel : ProductFormViewModel
{
    [Required(ErrorMessage = "Le nom de la variante est obligatoire.")]
    [StringLength(100, ErrorMessage = "Le nom de la variante ne doit pas dépasser 100 caractères.")]
    [Display(Name = "Nom de la variante")]
    public string DefaultVariantName { get; set; } = "Standard";

    [Required(ErrorMessage = "Le SKU est obligatoire.")]
    [StringLength(50, ErrorMessage = "Le SKU ne doit pas dépasser 50 caractères.")]
    [Display(Name = "SKU (référence unique)")]
    public string DefaultVariantSku { get; set; } = string.Empty;

    [Range(0, 1000000, ErrorMessage = "Le stock doit être compris entre 0 et 1 000 000.")]
    [Display(Name = "Stock initial")]
    public int DefaultStockQuantity { get; set; }

    [Range(0, 1000000, ErrorMessage = "Le seuil doit être compris entre 0 et 1 000 000.")]
    [Display(Name = "Seuil de stock faible")]
    public int DefaultLowStockThreshold { get; set; } = 5;
}

public class ProductDetailsViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? ShortDescription { get; set; }
    public string Description { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public decimal BasePrice { get; set; }
    public bool IsActive { get; set; }
    public string? MainImageUrl { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public int MaxImages { get; set; }

    public List<ProductVariantRowViewModel> Variants { get; set; } = [];
    public List<ProductImageRowViewModel> Images { get; set; } = [];

    public int ActiveVariantCount => Variants.Count(v => v.IsActive);
    public int TotalStock => Variants.Sum(v => v.StockQuantity);
}

public class ProductVariantRowViewModel
{
    public int Id { get; set; }
    public string VariantName { get; set; } = string.Empty;
    public string? ColorName { get; set; }
    public string? ColorCode { get; set; }
    public string Sku { get; set; } = string.Empty;
    public decimal EffectivePrice { get; set; }
    public bool HasOwnPrice { get; set; }
    public int StockQuantity { get; set; }
    public int LowStockThreshold { get; set; }
    public bool IsActive { get; set; }
    public string? ImageUrl { get; set; }
}

public class ProductImageRowViewModel
{
    public int Id { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public bool IsPrimary { get; set; }
}
