using Shiny.Web.Services.Reviews;

namespace Shiny.Web.Extensions;

public static class ReviewsExtensions
{
    /// <summary>Avis et notes (partie 7, lot A).</summary>
    public static IServiceCollection AddShinyReviews(this IServiceCollection services)
    {
        services.AddScoped<IReviewService, ReviewService>();
        return services;
    }
}
