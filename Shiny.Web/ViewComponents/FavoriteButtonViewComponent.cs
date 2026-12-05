using Microsoft.AspNetCore.Mvc;
using Shiny.Web.Services.Favorites;

namespace Shiny.Web.ViewComponents;

/// <summary>Cœur d'un produit. <c>compact</c> = icône seule sur une carte ; sinon bouton avec texte (fiche produit).</summary>
public class FavoriteButtonViewComponent(FavoriteLookup lookup) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync(int productId, bool compact = false)
    {
        var model = new FavoriteButtonModel(
            productId, compact, lookup.IsAuthenticated,
            lookup.IsAuthenticated && await lookup.IsFavoriteAsync(productId));
        return View(model);
    }
}

public sealed record FavoriteButtonModel(int ProductId, bool Compact, bool IsAuthenticated, bool IsFavorite);
