using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Shiny.Web.Data;
using Shiny.Web.Models;
using Shiny.Web.Models.Entities;
using Shiny.Web.Services.Pricing;
using Shiny.Web.ViewModels.Carts;

namespace Shiny.Web.Services.Carts;

/// <summary>
/// Panier enregistré en base (un par client). Le navigateur n'envoie que des identifiants et des quantités :
/// prix, disponibilité et stock sont toujours relus et vérifiés ici.
/// </summary>
public class CartService(
    ApplicationDbContext db,
    IOptions<ShopOptions> shopOptions,
    IPriceService prices,
    TimeProvider timeProvider,
    ILogger<CartService> logger) : ICartService
{
    private DateTime Now => timeProvider.GetUtcNow().UtcDateTime;

    public async Task<CartViewModel> GetCartAsync(string userId, CancellationToken ct = default)
    {
        var rows = await db.CartItems
            .AsNoTracking()
            .Where(i => i.Cart!.UserId == userId)
            .OrderBy(i => i.AddedAt)
            .ThenBy(i => i.Id)
            .Select(i => new
            {
                i.Id,
                i.Quantity,
                VariantId = i.ProductVariantId,
                VariantName = i.ProductVariant!.VariantName,
                ColorName = i.ProductVariant!.ColorName,
                ColorCode = i.ProductVariant!.ColorCode,
                VariantPrice = i.ProductVariant!.VariantPrice,
                Stock = i.ProductVariant!.StockQuantity,
                VariantActive = i.ProductVariant!.IsActive,
                VariantImage = i.ProductVariant!.ImageUrl,
                ProductId = i.ProductVariant!.ProductId,
                ProductName = i.ProductVariant!.Product!.Name,
                BasePrice = i.ProductVariant!.Product!.BasePrice,
                MainImage = i.ProductVariant!.Product!.MainImageUrl,
                ProductActive = i.ProductVariant!.Product!.IsActive,
                CategoryId = i.ProductVariant!.Product!.CategoryId,
                CategoryActive = i.ProductVariant!.Product!.Category!.IsActive
            })
            .ToListAsync(ct);

        // Partie 5 : soldes en cours, revérifiées à chaque affichage (une solde expirée ne s'applique plus).
        var discounts = await prices.GetActiveDiscountsAsync(rows.Select(r => r.ProductId), ct);

        var lines = rows.Select(r =>
        {
            var max = CartRules.MaxQuantity(r.Stock);
            var purchasable = r.VariantActive && r.ProductActive && r.CategoryActive && max > 0;
            var regularPrice = CartRules.UnitPrice(r.VariantPrice, r.BasePrice);
            var discount = discounts.GetValueOrDefault(r.ProductId);

            return new CartLineViewModel
            {
                ItemId = r.Id,
                ProductId = r.ProductId,
                VariantId = r.VariantId,
                ProductName = r.ProductName,
                VariantName = r.VariantName,
                ColorName = r.ColorName,
                ColorCode = r.ColorCode,
                ImageUrl = ProductImageUrl.Resolve(
                    string.IsNullOrWhiteSpace(r.VariantImage) ? r.MainImage : r.VariantImage, r.CategoryId),
                RegularUnitPrice = regularPrice,
                UnitPrice = discount?.Apply(regularPrice) ?? regularPrice,
                Quantity = r.Quantity,
                MaxQuantity = max,
                State = !purchasable ? CartLineState.Unavailable
                      : r.Quantity > max ? CartLineState.LimitedStock
                      : CartLineState.Available
            };
        }).ToList();

        // Sous-total au prix normal, puis les soldes à part (cahier des charges, § 5.3).
        var subtotal = lines.Sum(l => l.RegularLineTotal);
        var productDiscount = lines.Sum(l => l.DiscountTotal);
        var promoDiscount = 0m;     // code promo : ajouté par PromoCartService
        var hasPurchasable = lines.Any(l => l.State != CartLineState.Unavailable);
        var delivery = hasPurchasable ? Math.Max(0m, shopOptions.Value.DeliveryFee) : 0m;

        return new CartViewModel
        {
            Lines = lines,
            Subtotal = subtotal,
            ProductDiscountTotal = productDiscount,
            PromoDiscountTotal = promoDiscount,
            DeliveryFee = delivery,
            // Une réduction ne rend jamais le montant des articles négatif.
            Total = Math.Max(0m, subtotal - productDiscount - promoDiscount) + delivery
        };
    }

    public async Task<int> GetItemCountAsync(string userId, CancellationToken ct = default)
        => await db.CartItems
            .Where(i => i.Cart!.UserId == userId)
            .SumAsync(i => (int?)i.Quantity, ct) ?? 0;

    public async Task<CartResult> AddAsync(string userId, int variantId, int quantity, CancellationToken ct = default)
    {
        if (variantId <= 0)
        {
            return CartResult.Fail("Choisissez une option avant d'ajouter le produit au panier.");
        }

        if (quantity < 1)
        {
            return CartResult.Fail("La quantité doit être d'au moins 1.");
        }

        var variant = await db.ProductVariants
            .AsNoTracking()
            .Include(v => v.Product!)
                .ThenInclude(p => p.Category)
            .FirstOrDefaultAsync(v => v.Id == variantId, ct);

        if (variant is null)
        {
            return CartResult.Fail("Ce produit n'existe pas ou n'est plus disponible.");
        }

        var productId = variant.ProductId;
        var label = Label(variant);

        if (!CartRules.IsPurchasable(variant))
        {
            return CartResult.Fail($"« {label} » n'est plus disponible à la vente.", productId);
        }

        var limit = CartRules.MaxQuantity(variant.StockQuantity);
        if (limit == 0)
        {
            return CartResult.Fail($"« {label} » est en rupture de stock.", productId);
        }

        var cart = await GetOrCreateCartAsync(userId, ct);
        var item = await db.CartItems.FirstOrDefaultAsync(i => i.CartId == cart.Id && i.ProductVariantId == variantId, ct);
        var current = item?.Quantity ?? 0;

        if (current >= limit)
        {
            return CartResult.Fail(
                limit == CartRules.MaxQuantityPerLine
                    ? $"Votre panier contient déjà {current} « {label} » : c'est le maximum par article ({CartRules.MaxQuantityPerLine})."
                    : $"Il ne reste que {limit} « {label} » en stock et votre panier en contient déjà {current}.",
                productId);
        }

        var wanted = current + quantity;
        var newQuantity = Math.Min(wanted, limit);

        if (item is null)
        {
            db.CartItems.Add(new CartItem
            {
                CartId = cart.Id,
                ProductVariantId = variantId,
                Quantity = newQuantity,
                AddedAt = Now
            });
        }
        else
        {
            item.Quantity = newQuantity;
        }

        cart.UpdatedAt = Now;

        if (!await TrySaveAsync(ct))
        {
            return CartResult.Fail("Le panier n'a pas pu être mis à jour. Réessayez.", productId);
        }

        var added = newQuantity - current;
        if (newQuantity < wanted)
        {
            return CartResult.Limited(
                $"Stock limité : {added} « {label} » ajouté{(added > 1 ? "s" : "")}. Votre panier en contient {newQuantity}.",
                productId);
        }

        return CartResult.Ok(
            added == 1
                ? $"« {label} » a été ajouté au panier."
                : $"{added} « {label} » ont été ajoutés au panier.",
            productId);
    }

    public async Task<CartResult> UpdateQuantityAsync(string userId, int cartItemId, int quantity, CancellationToken ct = default)
    {
        if (quantity < 0)
        {
            return CartResult.Fail("La quantité ne peut pas être négative.");
        }

        if (quantity == 0)
        {
            return await RemoveAsync(userId, cartItemId, ct);
        }

        var item = await FindOwnedItemAsync(userId, cartItemId, ct);
        if (item is null)
        {
            return CartResult.Fail("Cet article n'est plus dans votre panier.");
        }

        var variant = item.ProductVariant!;
        var label = Label(variant);
        var limit = CartRules.MaxQuantity(variant.StockQuantity);

        if (!CartRules.IsPurchasable(variant) || limit == 0)
        {
            return CartResult.Fail($"« {label} » n'est plus disponible : retirez-le du panier.", variant.ProductId);
        }

        var newQuantity = Math.Min(quantity, limit);
        item.Quantity = newQuantity;
        item.Cart!.UpdatedAt = Now;

        if (!await TrySaveAsync(ct))
        {
            return CartResult.Fail("La quantité n'a pas pu être modifiée. Réessayez.", variant.ProductId);
        }

        return newQuantity < quantity
            ? CartResult.Limited(
                $"Stock limité : la quantité de « {label} » a été ramenée à {newQuantity}.", variant.ProductId)
            : CartResult.Ok("Quantité mise à jour, total recalculé.", variant.ProductId);
    }

    public async Task<CartResult> RemoveAsync(string userId, int cartItemId, CancellationToken ct = default)
    {
        var item = await FindOwnedItemAsync(userId, cartItemId, ct);
        if (item is null)
        {
            return CartResult.Fail("Cet article n'est plus dans votre panier.");
        }

        var label = Label(item.ProductVariant!);
        var productId = item.ProductVariant!.ProductId;

        db.CartItems.Remove(item);
        item.Cart!.UpdatedAt = Now;

        if (!await TrySaveAsync(ct))
        {
            return CartResult.Fail("L'article n'a pas pu être retiré. Réessayez.", productId);
        }

        return CartResult.Ok($"« {label} » a été retiré du panier.", productId);
    }

    public async Task ClearAsync(string userId, CancellationToken ct = default)
    {
        // Chargement puis suppression : fonctionne aussi dans la transaction de la commande (partie 6).
        var items = await db.CartItems.Where(i => i.Cart!.UserId == userId).ToListAsync(ct);
        if (items.Count == 0)
        {
            return;
        }

        db.CartItems.RemoveRange(items);
        await db.SaveChangesAsync(ct);
    }

    /// <summary>Ligne du panier de CET utilisateur uniquement : l'identifiant d'une autre personne donne null.</summary>
    private Task<CartItem?> FindOwnedItemAsync(string userId, int cartItemId, CancellationToken ct)
        => db.CartItems
            .Include(i => i.Cart)
            .Include(i => i.ProductVariant!)
                .ThenInclude(v => v.Product!)
                    .ThenInclude(p => p.Category)
            .FirstOrDefaultAsync(i => i.Id == cartItemId && i.Cart!.UserId == userId, ct);

    private async Task<Cart> GetOrCreateCartAsync(string userId, CancellationToken ct)
    {
        var cart = await db.Carts.FirstOrDefaultAsync(c => c.UserId == userId, ct);
        if (cart is not null)
        {
            return cart;
        }

        var now = Now;
        cart = new Cart { UserId = userId, CreatedAt = now, UpdatedAt = now };
        db.Carts.Add(cart);

        try
        {
            await db.SaveChangesAsync(ct);
            return cart;
        }
        catch (DbUpdateException)
        {
            // Deux ajouts simultanés (double clic) : l'autre requête a déjà créé le panier.
            db.Entry(cart).State = EntityState.Detached;
            return await db.Carts.FirstAsync(c => c.UserId == userId, ct);
        }
    }

    private async Task<bool> TrySaveAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateException ex)
        {
            // Double clic sur « Ajouter » (index unique), ou variante supprimée entre-temps.
            logger.LogWarning(ex, "Mise à jour du panier refusée par la base.");
            db.ChangeTracker.Clear();
            return false;
        }
    }

    private static string Label(ProductVariant variant)
    {
        var productName = variant.Product?.Name ?? "Produit";
        return string.IsNullOrWhiteSpace(variant.VariantName)
            ? productName
            : $"{productName} ({variant.VariantName})";
    }
}
