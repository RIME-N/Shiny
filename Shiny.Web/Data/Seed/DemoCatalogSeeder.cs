using Microsoft.EntityFrameworkCore;
using Shiny.Web.Models.Entities;

namespace Shiny.Web.Data.Seed;

/// <summary>Ajoute ou retire les produits de démonstration. Développement uniquement (voir CatalogExtensions).</summary>
public static class DemoCatalogSeeder
{
    public static async Task SeedAsync(ApplicationDbContext db, ILogger logger, CancellationToken ct = default)
    {
        // On ne touche jamais à une base qui contient déjà des produits (vrais ou de démonstration).
        if (await db.Products.AnyAsync(ct))
        {
            logger.LogInformation("Produits de démonstration non ajoutés : la table Products contient déjà des produits.");
            return;
        }

        var categoryIds = await db.Categories.Select(c => c.Id).ToListAsync(ct);
        var products = DemoCatalogData.Build(DateTime.UtcNow, categoryIds);

        db.Products.AddRange(products);
        await db.SaveChangesAsync(ct);

        logger.LogInformation("{Count} produits de démonstration ajoutés.", products.Count);
    }

    public static async Task RemoveAsync(ApplicationDbContext db, ILogger logger, CancellationToken ct = default)
    {
        var demo = await db.Products
            .Where(p => p.Variants.Any(v => v.Sku.StartsWith(DemoCatalogData.SkuPrefix)))
            .ToListAsync(ct);

        if (demo.Count == 0)
        {
            return;
        }

        // Les variantes et les images sont supprimées par la cascade définie dans la base.
        db.Products.RemoveRange(demo);
        await db.SaveChangesAsync(ct);

        logger.LogInformation("{Count} produits de démonstration supprimés.", demo.Count);
    }
}
