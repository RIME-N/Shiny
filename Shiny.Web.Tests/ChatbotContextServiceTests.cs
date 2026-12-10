using Shiny.Web.Models.Entities;
using Shiny.Web.Services.Chatbot;

namespace Shiny.Web.Tests;

public class ChatbotContextServiceTests
{
    private static async Task<ChatbotContextService> SeedAsync()
    {
        var db = Make.Db();
        var makeup = new Category { Name = "Maquillage", IsActive = true };
        var hidden = new Category { Name = "Archives", IsActive = false };
        db.Products.AddRange(
            new Product { Name = "Mascara Waterproof Noir", Description = "mascara waterproof tenue 24h", BasePrice = 22.5m, Category = makeup,
                          Variants = [new ProductVariant { VariantName = "Noir", Sku = "MW-1", StockQuantity = 5 }] },
            new Product { Name = "Rouge à lèvres Rose", Description = "rouge à lèvres rose satiné", BasePrice = 45m, Category = makeup,
                          Variants = [new ProductVariant { VariantName = "Rose", Sku = "RL-1", StockQuantity = 0 }] },
            new Product { Name = "Rouge à lèvres Corail", Description = "rouge à lèvres corail mat", BasePrice = 25m, Category = makeup,
                          Variants = [new ProductVariant { VariantName = "Corail", Sku = "RL-2", StockQuantity = 3 }] },
            new Product { Name = "Mascara retiré", Description = "x", BasePrice = 10m, IsActive = false, Category = makeup },
            new Product { Name = "Mascara archivé", Description = "x", BasePrice = 10m, Category = hidden });
        await db.SaveChangesAsync();
        return new ChatbotContextService(db, new NoDiscounts(), Make.Options(), TimeProvider.System);
    }

    [Fact]
    public async Task Un_produit_existant_est_trouve_avec_son_prix_et_son_stock()
    {
        var context = await (await SeedAsync()).BuildAsync("Avez-vous un mascara waterproof ?");

        var card = Assert.Single(context.Cards);
        Assert.Equal("Mascara Waterproof Noir", card.Name);
        Assert.Equal("22,500\u00A0DT", card.Price);
        Assert.True(card.InStock);
        Assert.StartsWith("/Catalog/Details/", card.Url);
        Assert.Contains("Mascara Waterproof Noir", context.Text);
        Assert.Contains("22,500\u00A0DT", context.Text);
        Assert.Contains("disponible", context.Text);
    }

    [Fact]
    public async Task Les_produits_inactifs_ou_de_categorie_inactive_restent_invisibles()
    {
        var context = await (await SeedAsync()).BuildAsync("mascara");

        Assert.DoesNotContain(context.Cards, c => c.Name.Contains("retiré") || c.Name.Contains("archivé"));
    }

    [Fact]
    public async Task Le_budget_maximum_est_applique()
    {
        var context = await (await SeedAsync()).BuildAsync("Je cherche un rouge à lèvres à moins de 30 DT");

        var card = Assert.Single(context.Cards);
        Assert.Equal("Rouge à lèvres Corail", card.Name);
    }

    [Fact]
    public async Task Rupture_de_stock_signalee()
    {
        var context = await (await SeedAsync()).BuildAsync("rouge à lèvres rose");

        Assert.Contains(context.Cards, c => c.Name.Contains("Rose") && !c.InStock);
    }

    [Fact]
    public async Task Aucun_produit_ne_correspond_message_clair_et_aucune_carte()
    {
        var context = await (await SeedAsync()).BuildAsync("Avez-vous un vernis à ongles ?");

        Assert.Empty(context.Cards);
        Assert.Contains("AUCUN produit du catalogue ne correspond", context.Text);
    }

    [Fact]
    public async Task Sans_mot_de_recherche_aucune_requete_produit()
    {
        var context = await (await SeedAsync()).BuildAsync("Bonjour, merci");

        Assert.Empty(context.Cards);
        Assert.Contains("Aucune recherche de produit", context.Text);
        Assert.Contains("Maquillage", context.Text);
        Assert.DoesNotContain("Archives", context.Text);
    }

    [Fact]
    public async Task Le_nombre_de_produits_est_limite()
    {
        var db = Make.Db();
        var cat = new Category { Name = "Soins", IsActive = true };
        for (var i = 1; i <= 12; i++)
        {
            db.Products.Add(new Product { Name = $"Crème hydratante {i}", Description = "d", BasePrice = 10, Category = cat });
        }

        await db.SaveChangesAsync();
        var service = new ChatbotContextService(db, new NoDiscounts(), Make.Options(o => o.MaxProducts = 3), TimeProvider.System);

        var context = await service.BuildAsync("crème hydratante");

        Assert.Equal(3, context.Cards.Count);
    }
}
