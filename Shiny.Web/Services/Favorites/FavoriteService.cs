using Microsoft.EntityFrameworkCore;
using Shiny.Web.Data;
using Shiny.Web.Models;
using Shiny.Web.Models.Entities;
using Shiny.Web.Services.Carts;
using Shiny.Web.Services.Pricing;
using Shiny.Web.ViewModels.Favorites;

namespace Shiny.Web.Services.Favorites;

public class FavoriteService(
    ApplicationDbContext db, ICartService cart, IPriceService prices, ILogger<FavoriteService> logger) : IFavoriteService
{
    public async Task<FavoriteToggleResult> ToggleAsync(string userId, int productId, CancellationToken ct = default)
    {
        var existing = await db.Set<Favorite>().FirstOrDefaultAsync(f => f.UserId == userId && f.ProductId == productId, ct);
        var name = await db.Products.AsNoTracking().Where(p => p.Id == productId).Select(p => p.Name).FirstOrDefaultAsync(ct);

        if (existing is not null)
        {
            // Retirer est toujours permis, même si le produit a été désactivé depuis.
            db.Set<Favorite>().Remove(existing);
            await db.SaveChangesAsync(ct);
            return new(true, false, await CountAsync(userId, ct), CartMessageType.Success,
                $"« {name ?? "Produit"} » a été retiré de vos favoris.");
        }

        var active = await db.Products.AsNoTracking()
            .AnyAsync(p => p.Id == productId && p.IsActive && p.Category!.IsActive, ct);
        if (name is null || !active)
        {
            return new(false, false, await CountAsync(userId, ct), CartMessageType.Error,
                "Ce produit n'existe pas ou n'est plus disponible.");
        }

        db.Set<Favorite>().Add(new Favorite { UserId = userId, ProductId = productId, CreatedAt = DateTime.UtcNow });
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex)
        {
            // Double clic : l'index unique (UserId, ProductId) a refusé le doublon, le produit est déjà favori.
            logger.LogInformation(ex, "Favori déjà enregistré.");
            db.ChangeTracker.Clear();
        }

        return new(true, true, await CountAsync(userId, ct), CartMessageType.Success,
            $"« {name} » a été ajouté à vos favoris.");
    }

    private static decimal Discounted(decimal price, ActiveDiscount? discount) => discount?.Apply(price) ?? price;

    public async Task<FavoritesViewModel> GetAsync(string userId, CancellationToken ct = default)
    {
        var rows = await db.Set<Favorite>()
            .AsNoTracking()
            .Where(f => f.UserId == userId)
            .OrderByDescending(f => f.CreatedAt)
            .ThenByDescending(f => f.Id)
            .Select(f => new
            {
                f.ProductId,
                f.CreatedAt,
                f.Product!.Name,
                CategoryName = f.Product!.Category!.Name,
                CategoryId = f.Product!.CategoryId,
                f.Product!.MainImageUrl,
                f.Product!.BasePrice,
                ProductActive = f.Product!.IsActive,
                CategoryActive = f.Product!.Category!.IsActive,
                Variants = f.Product!.Variants
                    .Where(v => v.IsActive)
                    .OrderBy(v => v.Id)
                    .Select(v => new { v.Id, v.VariantName, v.ColorCode, v.VariantPrice, v.StockQuantity })
                    .ToList()
            })
            .ToListAsync(ct);

        // Partie 5 : prix soldés du jour.
        var discounts = await prices.GetActiveDiscountsAsync(rows.Select(r => r.ProductId), ct);

        var items = rows.Select(r =>
        {
            var discount = discounts.GetValueOrDefault(r.ProductId);
            var variants = r.Variants.Select(v => new FavoriteVariantOption
            {
                Id = v.Id,
                Name = v.VariantName,
                ColorCode = v.ColorCode,
                UnitPrice = Discounted(CartRules.UnitPrice(v.VariantPrice, r.BasePrice), discount),
                MaxQuantity = CartRules.MaxQuantity(v.StockQuantity)
            }).ToList();

            var availability = !r.ProductActive || !r.CategoryActive || variants.Count == 0
                ? FavoriteAvailability.Unavailable
                : variants.Any(v => v.InStock) ? FavoriteAvailability.Available : FavoriteAvailability.OutOfStock;

            var priced = variants.Where(v => v.InStock).ToList();
            if (priced.Count == 0) priced = variants;
            var unitPrices = priced.Select(v => v.UnitPrice).ToList();

            return new FavoriteItemViewModel
            {
                ProductId = r.ProductId,
                Name = r.Name,
                CategoryName = r.CategoryName,
                ImageUrl = ProductImageUrl.Resolve(r.MainImageUrl, r.CategoryId),
                Price = unitPrices.Count > 0 ? unitPrices.Min() : Discounted(CartRules.UnitPrice(null, r.BasePrice), discount),
                PricesDiffer = unitPrices.Distinct().Count() > 1,
                Availability = availability,
                Variants = variants,
                AddedAt = r.CreatedAt
            };
        }).ToList();

        return new FavoritesViewModel { Items = items };
    }

    public async Task<CartResult> TransferToCartAsync(
        string userId, IReadOnlyList<FavoriteTransferRequest> requests, CancellationToken ct = default)
    {
        if (requests.Count == 0)
        {
            return CartResult.Fail("Sélectionnez au moins un favori à ajouter au panier.");
        }

        // Seuls les produits réellement présents dans les favoris de CE client peuvent être transférés.
        var favorites = (await GetAsync(userId, ct)).Items.ToDictionary(i => i.ProductId);

        var added = 0;
        var limited = false;
        var problems = new List<string>();

        foreach (var request in requests.DistinctBy(r => r.ProductId))
        {
            if (!favorites.TryGetValue(request.ProductId, out var item))
            {
                problems.Add("un produit n'est pas dans vos favoris");
                continue;
            }

            if (!item.CanAddToCart)
            {
                problems.Add($"« {item.Name} » n'est plus disponible");
                continue;
            }

            var variant = item.Variants.FirstOrDefault(v => v.Id == request.VariantId);
            if (variant is null)
            {
                // Aucune variante choisie : acceptable seulement s'il n'y a pas d'ambiguïté.
                var inStock = item.Variants.Where(v => v.InStock).ToList();
                if (item.Variants.Count == 1 || inStock.Count == 1)
                {
                    variant = inStock.FirstOrDefault();
                }
            }

            if (variant is null)
            {
                problems.Add($"choisissez une option pour « {item.Name} »");
                continue;
            }

            if (!variant.InStock)
            {
                problems.Add($"« {item.Name} » ({variant.Name}) est en rupture de stock");
                continue;
            }

            var result = await cart.AddAsync(userId, variant.Id, Math.Clamp(request.Quantity, 1, CartRules.MaxQuantityPerLine), ct);
            if (!result.Succeeded)
            {
                problems.Add(result.Message.TrimEnd('.'));
                continue;
            }

            added++;
            limited |= result.Type == CartMessageType.Warning;
        }

        var noun = added > 1 ? "produits ont été ajoutés" : "produit a été ajouté";
        var shown = string.Join(" ; ", problems.Take(3)) + (problems.Count > 3 ? $" ; et {problems.Count - 3} autre(s)" : "");

        if (added == 0)
        {
            return CartResult.Fail($"Aucun produit ajouté : {shown}.");
        }

        if (problems.Count > 0)
        {
            return CartResult.Limited($"{added} {noun} au panier. Non ajoutés : {shown}.");
        }

        return limited
            ? CartResult.Limited($"{added} {noun} au panier (quantité limitée par le stock pour certains).")
            : CartResult.Ok($"{added} {noun} au panier. Vos favoris sont conservés.");
    }

    private Task<int> CountAsync(string userId, CancellationToken ct)
        => db.Set<Favorite>().CountAsync(f => f.UserId == userId, ct);
}
