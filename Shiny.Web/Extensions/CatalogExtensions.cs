using Microsoft.Extensions.DependencyInjection.Extensions;
using Shiny.Web.Data;
using Shiny.Web.Data.Seed;
using Shiny.Web.Models;
using Shiny.Web.Services.Catalog;
using Shiny.Web.Services.Contact;

namespace Shiny.Web.Extensions;

/// <summary>Catalogue public et contact (partie 3, lot B), regroupés pour garder Program.cs court.</summary>
public static class CatalogExtensions
{
    public static IServiceCollection AddShinyCatalog(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<ShopOptions>(configuration.GetSection(ShopOptions.SectionName));

        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<ICatalogService, CatalogService>();
        services.AddScoped<IContactService, ContactService>();
        services.AddScoped<ContactSpamGuard>();

        return services;
    }

    /// <summary>
    /// Développement uniquement. Seed:DemoProducts = true ajoute des produits fictifs sur une base sans produit ;
    /// Seed:RemoveDemoProducts = true les supprime. Rien ne se passe en production.
    /// </summary>
    public static async Task SeedDemoCatalogAsync(this WebApplication app)
    {
        if (!app.Environment.IsDevelopment())
        {
            return;
        }

        var addDemo = app.Configuration.GetValue<bool>("Seed:DemoProducts");
        var removeDemo = app.Configuration.GetValue<bool>("Seed:RemoveDemoProducts");
        if (!addDemo && !removeDemo)
        {
            return;
        }

        using var scope = app.Services.CreateScope();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DemoCatalogSeeder");

        try
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            if (removeDemo)
            {
                await DemoCatalogSeeder.RemoveAsync(db, logger);
            }
            else
            {
                await DemoCatalogSeeder.SeedAsync(db, logger);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Produits de démonstration non traités. Les migrations sont-elles appliquées (dotnet ef database update) ?");
        }
    }
}
