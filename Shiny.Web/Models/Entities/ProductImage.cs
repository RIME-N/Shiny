using System.ComponentModel.DataAnnotations;

namespace Shiny.Web.Models.Entities;

public class ProductImage
{
    public int Id { get; set; }

    [Required, StringLength(500)]
    public string ImageUrl { get; set; } = string.Empty;

    public bool IsPrimary { get; set; }

    public int DisplayOrder { get; set; }

    public int ProductId { get; set; }
    public Product? Product { get; set; }
}
