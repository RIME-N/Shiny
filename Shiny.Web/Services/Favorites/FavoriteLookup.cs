using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Shiny.Web.Data;
using Shiny.Web.Models.Entities;

namespace Shiny.Web.Services.Favorites;

/// <summary>
/// Liste des produits favoris de la personne connectée, chargée UNE fois par requête :
/// une page de 12 cartes affiche 12 cœurs avec une seule requête SQL.
/// </summary>
public class FavoriteLookup(IHttpContextAccessor http, ApplicationDbContext db)
{
    private HashSet<int>? _ids;

    public string? UserId => http.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);

    public bool IsAuthenticated => http.HttpContext?.User.Identity?.IsAuthenticated == true && UserId is not null;

    public async Task<HashSet<int>> GetIdsAsync(CancellationToken ct = default)
    {
        if (_ids is not null)
        {
            return _ids;
        }

        var userId = UserId;
        _ids = userId is null
            ? []
            : (await db.Set<Favorite>().AsNoTracking()
                   .Where(f => f.UserId == userId)
                   .Select(f => f.ProductId)
                   .ToListAsync(ct)).ToHashSet();

        return _ids;
    }

    public async Task<bool> IsFavoriteAsync(int productId, CancellationToken ct = default)
        => (await GetIdsAsync(ct)).Contains(productId);

    public async Task<int> CountAsync(CancellationToken ct = default)
        => (await GetIdsAsync(ct)).Count;
}
