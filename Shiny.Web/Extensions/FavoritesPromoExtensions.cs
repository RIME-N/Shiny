using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shiny.Web.Data;
using Shiny.Web.Models.Entities;
using Shiny.Web.Services.Carts;
using Shiny.Web.Services.Favorites;
using Shiny.Web.Services.Promo;

namespace Shiny.Web.Extensions;

/// <summary>Favoris et codes promo (partie 4, lot B), regroupés pour garder Program.cs court.</summary>
public static class FavoritesPromoExtensions
{
    /// <summary>
    /// À appeler APRÈS <c>AddShinyCart()</c> : le panier du lot A est enveloppé par <see cref="PromoCartService"/>
    /// (réduction du code promo ajoutée au total). Aucun fichier du lot A n'est modifié.
    /// </summary>
    public static IServiceCollection AddShinyFavoritesAndPromo(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddHttpContextAccessor();
        services.AddMemoryCache();

        var cartDescriptor = services.LastOrDefault(d => d.ServiceType == typeof(ICartService))
            ?? throw new InvalidOperationException(
                "AddShinyFavoritesAndPromo() doit être appelé après AddShinyCart() dans Program.cs.");

        if (cartDescriptor.ImplementationType != typeof(CartService))
        {
            // Déjà enveloppé, ou le panier a changé de classe : on ne devine pas.
            throw new InvalidOperationException(
                "ICartService n'est pas enregistré avec CartService : vérifiez l'ordre dans Program.cs.");
        }

        // CartService devient injectable directement ; ICartService pointe sur l'enveloppe.
        services.Remove(cartDescriptor);
        services.AddScoped<CartService>();
        services.AddScoped<ICartService>(sp =>
            new PromoCartService(sp.GetRequiredService<CartService>(), sp.GetRequiredService<IPromoCodeService>()));

        services.AddScoped<IPromoCodeService, PromoCodeService>();
        services.AddScoped<IPromoCodeAdminService, PromoCodeAdminService>();
        services.AddScoped<IFavoriteService, FavoriteService>();
        services.AddScoped<FavoriteLookup>();

        return services;
    }

    /// <summary>
    /// Développement uniquement (Seed:DemoPromoCodes = true) : ajoute des codes d'essai si la table est vide.
    /// Rien ne se passe en production.
    /// </summary>
    public static async Task SeedDemoPromoCodesAsync(this WebApplication app)
    {
        if (!app.Environment.IsDevelopment() || !app.Configuration.GetValue<bool>("Seed:DemoPromoCodes"))
        {
            return;
        }

        using var scope = app.Services.CreateScope();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DemoPromoSeeder");

        try
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            if (await db.Set<PromoCode>().AnyAsync())
            {
                return;
            }

            var today = PromoRules.Today(DateTimeOffset.UtcNow);
            db.Set<PromoCode>().AddRange(
                new PromoCode { Code = "BIENVENUE10", Description = "10 % sur votre panier", DiscountType = PromoDiscountType.Percentage,
                    DiscountValue = 10m, StartDate = today.AddDays(-1), EndDate = today.AddMonths(6) },
                new PromoCode { Code = "SHINY5", Description = "5 DT dès 30 DT d'achats", DiscountType = PromoDiscountType.FixedAmount,
                    DiscountValue = 5m, MinimumOrderAmount = 30m, StartDate = today.AddDays(-1), EndDate = today.AddMonths(6),
                    PerUserUsageLimit = 1 },
                new PromoCode { Code = "CUMUL15", Description = "15 % cumulable avec les soldes", DiscountType = PromoDiscountType.Percentage,
                    DiscountValue = 15m, StartDate = today.AddDays(-1), EndDate = today.AddMonths(3), CanCombineWithProductDiscounts = true },
                new PromoCode { Code = "UNSEUL", Description = "Une seule utilisation au total (test de limite)", DiscountType = PromoDiscountType.FixedAmount,
                    DiscountValue = 3m, StartDate = today.AddDays(-1), EndDate = today.AddMonths(1), GlobalUsageLimit = 1 },
                new PromoCode { Code = "EXPIRE", Description = "Code expiré (test TC11)", DiscountType = PromoDiscountType.Percentage,
                    DiscountValue = 20m, StartDate = today.AddMonths(-3), EndDate = today.AddDays(-1) });

            await db.SaveChangesAsync();
            logger.LogInformation("Codes promo de démonstration ajoutés.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Codes promo de démonstration non ajoutés. La migration AddFavoritesAndPromo est-elle appliquée ?");
        }
    }
}
