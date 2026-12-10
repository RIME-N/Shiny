using Shiny.Web.ViewModels.Reviews;

namespace Shiny.Web.Services.Reviews;

public enum ReviewSaveResult
{
    Created,
    Updated,
    NotEligible,
    InvalidRating,
    ProductNotFound
}

public interface IReviewService
{
    /// <summary>Note moyenne et nombre d'avis VISIBLES, en une seule requête pour toute une liste de produits.</summary>
    Task<IReadOnlyDictionary<int, RatingSummary>> GetSummariesAsync(IEnumerable<int> productIds, CancellationToken ct = default);

    /// <summary>Avis d'un produit pour la fiche : liste paginée, et situation du visiteur (peut-il noter ? a-t-il déjà noté ?).</summary>
    Task<ProductReviewsViewModel> GetForProductAsync(int productId, string? userId, int page, CancellationToken ct = default);

    /// <summary>Crée ou modifie l'avis du client. Refusé si aucune commande livrée ne contient ce produit.</summary>
    Task<ReviewSaveResult> SaveAsync(string userId, int productId, int rating, string? comment, CancellationToken ct = default);

    // Administration
    Task<AdminReviewListViewModel> ListForAdminAsync(string? query, int? rating, string? state, int page, CancellationToken ct = default);
    Task<bool> SetVisibleAsync(int reviewId, bool visible, CancellationToken ct = default);
}
