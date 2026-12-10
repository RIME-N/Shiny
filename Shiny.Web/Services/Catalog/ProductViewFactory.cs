using Shiny.Web.Models.Entities;
using Shiny.Web.Services.Pricing;
using Shiny.Web.Services.Reviews;
using Shiny.Web.ViewModels;

namespace Shiny.Web.Services.Catalog;

/// <summary>
/// Construit les cartes et la fiche produit avec les prix du jour (soldes comprises).
/// Une seule requête de soldes pour toute une page de produits.
/// Partie 7 : la note moyenne (avis visibles) est ajoutée ici aussi.
/// </summary>
public class ProductViewFactory(IPriceService prices, IReviewService reviews)
{
    public async Task<IReadOnlyList<ProductCardViewModel>> ToCardsAsync(
        IEnumerable<Product> products, CancellationToken ct = default)
    {
        var list = products.ToList();
        if (list.Count == 0)
        {
            return [];
        }

        var ids = list.Select(p => p.Id).ToList();
        var discounts = await prices.GetActiveDiscountsAsync(ids, ct);
        var ratings = await reviews.GetSummariesAsync(ids, ct);
        return list.Select(p => WithRating(ProductMapper.ToCard(p, discounts.GetValueOrDefault(p.Id)), ratings)).ToList();
    }

    public async Task<ProductDetailsViewModel> ToDetailsAsync(
        Product product, IEnumerable<Product> related, CancellationToken ct = default)
    {
        var relatedList = related.ToList();
        var ids = relatedList.Select(p => p.Id).Append(product.Id).ToList();
        var discounts = await prices.GetActiveDiscountsAsync(ids, ct);
        var ratings = await reviews.GetSummariesAsync(ids, ct);

        var cards = relatedList.Select(p => WithRating(ProductMapper.ToCard(p, discounts.GetValueOrDefault(p.Id)), ratings)).ToList();
        var details = ProductMapper.ToDetails(product, cards, discounts.GetValueOrDefault(product.Id));
        if (ratings.TryGetValue(product.Id, out var own))
        {
            details.AverageRating = own.Average;
            details.ReviewCount = own.Count;
        }

        return details;
    }

    private static ProductCardViewModel WithRating(
        ProductCardViewModel card, IReadOnlyDictionary<int, ViewModels.Reviews.RatingSummary> ratings)
    {
        if (ratings.TryGetValue(card.Id, out var summary))
        {
            card.AverageRating = summary.Average;
            card.ReviewCount = summary.Count;
        }

        return card;
    }
}
