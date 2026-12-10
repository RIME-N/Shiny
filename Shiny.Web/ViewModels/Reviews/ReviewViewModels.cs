using System.ComponentModel.DataAnnotations;
using Shiny.Web.Services.Reviews;

namespace Shiny.Web.ViewModels.Reviews;

public sealed record RatingSummary(double Average, int Count);

public class ReviewItemViewModel
{
    public int Id { get; set; }
    public int Rating { get; set; }
    public string? Comment { get; set; }
    public string Author { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public bool IsMine { get; set; }
}

public class ReviewFormViewModel
{
    public int ProductId { get; set; }

    [Range(1, 5, ErrorMessage = "Choisissez une note de 1 à 5.")]
    public int Rating { get; set; }

    [StringLength(ReviewRules.MaxCommentLength, ErrorMessage = "Le commentaire ne peut pas dépasser 1000 caractères.")]
    public string? Comment { get; set; }
}

public class ProductReviewsViewModel
{
    public int ProductId { get; set; }
    public RatingSummary Summary { get; set; } = new(0, 0);
    public IReadOnlyList<ReviewItemViewModel> Items { get; set; } = [];
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; } = 1;

    public bool IsAuthenticated { get; set; }

    /// <summary>Le client a reçu une commande contenant ce produit.</summary>
    public bool CanReview { get; set; }

    /// <summary>Avis déjà déposé par ce client (à modifier), même s'il est masqué.</summary>
    public ReviewFormViewModel Form { get; set; } = new();
    public bool HasOwnReview { get; set; }
    public bool OwnReviewHidden { get; set; }
}

public class AdminReviewRowViewModel
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string Author { get; set; } = string.Empty;
    public string? Email { get; set; }
    public int Rating { get; set; }
    public string? Comment { get; set; }
    public bool IsVisible { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class AdminReviewListViewModel
{
    public IReadOnlyList<AdminReviewRowViewModel> Items { get; set; } = [];
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; } = 1;
    public int TotalCount { get; set; }
    public string? Query { get; set; }
    public int? Rating { get; set; }

    /// <summary>« visible », « hidden » ou vide (tous).</summary>
    public string? State { get; set; }
}
