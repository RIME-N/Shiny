using Microsoft.AspNetCore.Mvc;
using Shiny.Web.Services.Favorites;

namespace Shiny.Web.ViewComponents;

/// <summary>Lien « Favoris » du menu avec le nombre de produits.</summary>
public class FavoritesLinkViewComponent(FavoriteLookup lookup) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        var count = lookup.IsAuthenticated ? await lookup.CountAsync() : 0;
        return View(new FavoritesLinkModel(lookup.IsAuthenticated, count));
    }
}

public sealed record FavoritesLinkModel(bool IsAuthenticated, int Count);
