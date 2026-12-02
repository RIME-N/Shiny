using Shiny.Web.Models.Entities;

namespace Shiny.Web.Data.Seed;

/// <summary>
/// Produits fictifs pour développer le catalogue tant que l'administration des produits n'est pas terminée.
/// Tous les SKU commencent par « DEMO- » : on peut les retrouver et les supprimer sans toucher aux vrais produits.
/// Cas couverts : stock faible, rupture d'une variante, rupture totale, prix propre à une variante,
/// variante inactive, produit inactif (invisible), plus d'une page de résultats.
/// </summary>
public static class DemoCatalogData
{
    public const string SkuPrefix = "DEMO-";

    private sealed record V(string Name, string? ColorName, string? ColorCode, int Stock, decimal? Price = null, bool Active = true);

    public static List<Product> Build(DateTime nowUtc, IReadOnlyCollection<int> categoryIds)
    {
        var list = new List<Product>();
        var n = 0;

        void Add(int categoryId, string name, string shortDesc, string description, decimal price, double daysAgo, params V[] variants)
            => AddFull(categoryId, name, shortDesc, description, price, daysAgo, true, variants);

        void AddFull(int categoryId, string name, string shortDesc, string description, decimal price, double daysAgo, bool active, V[] variants)
        {
            if (!categoryIds.Contains(categoryId))
            {
                return;   // catégorie absente de la base : on ignore ce produit
            }

            n++;
            var product = new Product
            {
                Name = name,
                ShortDescription = shortDesc,
                Description = description,
                BasePrice = price,
                CategoryId = categoryId,
                IsActive = active,
                CreatedAt = nowUtc.AddDays(-daysAgo)
            };

            var i = 0;
            foreach (var v in variants)
            {
                i++;
                product.Variants.Add(new ProductVariant
                {
                    VariantName = v.Name,
                    ColorName = v.ColorName,
                    ColorCode = v.ColorCode,
                    Sku = $"{SkuPrefix}{n:000}-{i}",
                    VariantPrice = v.Price,
                    StockQuantity = v.Stock,
                    LowStockThreshold = 5,
                    IsActive = v.Active
                });
            }

            list.Add(product);
        }

        // 2 = Lèvres
        Add(2, "Rouge à lèvres Velours", "Fini velours, tenue longue durée.",
            "Un rouge à lèvres crémeux au fini velours. Sa formule confortable ne dessèche pas et reste agréable toute la journée.",
            29.900m, 2,
            new V("Rouge Passion", "Rouge", "#B0003A", 25),
            new V("Rose Poudré", "Rose", "#D88AA3", 4),
            new V("Nude Sable", "Nude", "#C69A82", 0));

        Add(2, "Gloss Éclat Miroir", "Un reflet brillant sans effet collant.",
            "Un gloss ultra brillant, non collant, qui donne du volume visuel aux lèvres. Se porte seul ou sur un rouge à lèvres.",
            18.500m, 5,
            new V("Transparent", "Transparent", "#F4E3E3", 40),
            new V("Rose Perle", "Rose", "#F2B8C6", 18));

        Add(2, "Baume à lèvres teinté", "Hydrate et colore en douceur.",
            "Un baume nourrissant qui apporte une touche de couleur naturelle. Idéal pour les lèvres sèches.",
            14.900m, 20,
            new V("Cerise", "Rouge", "#C2304A", 30),
            new V("Pêche", "Orangé", "#F0A58C", 22));

        // 3 = Visage
        Add(3, "Fond de teint Satin", "Couvrance modulable, fini satiné.",
            "Un fond de teint léger à la couvrance modulable. Il unifie le teint et laisse la peau respirer.",
            49.000m, 1,
            new V("Porcelaine", "Porcelaine", "#F3D9C6", 12),
            new V("Beige", "Beige", "#E3BE9B", 15),
            new V("Caramel", "Caramel", "#C48F65", 9),
            new V("Ébène", "Ébène", "#7A4B2E", 3));

        Add(3, "Poudre libre Soie", "Matifie sans marquer.",
            "Une poudre libre ultra fine qui fixe le maquillage et matifie la zone T sans effet masque.",
            32.000m, 9,
            new V("Translucide", "Translucide", "#F5EBDD", 20),
            new V("Doré", "Doré", "#E6C9A1", 0));

        Add(3, "Blush Pétale", "Une joue éclatante, facile à estomper.",
            "Un blush poudre soyeux, très pigmenté, qui s'estompe facilement pour un effet bonne mine.",
            26.500m, 3,
            new V("Rose", "Rose", "#E88FA7", 14),
            new V("Corail", "Corail", "#F08A6E", 11),
            new V("Pêche", "Pêche", "#F6B79A", 8));

        Add(3, "Enlumineur Aurore", "Un éclat lumineux sur les pommettes.",
            "Un enlumineur crème-poudre aux reflets nacrés, à appliquer sur les pommettes, l'arête du nez et l'arc de Cupidon.",
            34.900m, 12,
            new V("Or rosé", "Or rosé", "#E9B7A0", 6),
            new V("Champagne", "Champagne", "#EBD3A5", 7));

        // 4 = Yeux
        Add(4, "Mascara Volume Intense", "Cils volumisés, sans paquets.",
            "Un mascara qui sépare et épaissit les cils pour un regard intense. Brosse courbée facile à utiliser.",
            27.000m, 7,
            new V("Noir intense", "Noir", "#1C1A1B", 35),
            new V("Brun", "Brun", "#4B2E22", 10),
            new V("Bleu nuit (retiré)", "Bleu", "#1F2A55", 12, null, false));

        Add(4, "Eye-liner Précision", "Un trait net, de la finesse à l'intensité.",
            "Un feutre eye-liner à pointe fine pour un tracé précis. Résiste à l'eau et aux frottements légers.",
            19.900m, 14,
            new V("Noir", "Noir", "#111111", 50));

        Add(4, "Palette Yeux Sunset", "Neuf teintes chaudes, mates et irisées.",
            "Une palette de fards à paupières aux teintes chaudes, pour des regards du jour comme du soir.",
            54.000m, 4,
            new V("Sunset", "Orangé", "#D9825B", 7),
            new V("Dusk", "Violet", "#7A5A82", 5));

        // 5 = Soins de la peau
        Add(5, "Crème hydratante Aloé", "Hydratation légère pour tous les types de peau.",
            "Une crème légère à l'aloé vera qui hydrate sans laisser de film gras. Se porte matin et soir.",
            39.500m, 6,
            new V("Pot 50 ml", null, null, 18));

        Add(5, "Sérum Éclat Vitamine C", "Un teint plus lumineux en quelques semaines.",
            "Un sérum concentré en vitamine C pour illuminer le teint et atténuer les taches. À utiliser le matin.",
            59.000m, 11,
            new V("Flacon 15 ml", null, null, 10),
            new V("Flacon 30 ml", null, null, 6, 99.000m));

        Add(5, "Gel nettoyant doux", "Nettoie sans dessécher.",
            "Un gel moussant doux qui élimine impuretés et maquillage sans tirer sur la peau.",
            24.000m, 25,
            new V("150 ml", null, null, 25),
            new V("300 ml", null, null, 14, 38.000m));

        // 6 = Parfums
        Add(6, "Eau de parfum Rose Ambrée", "Rose, ambre et musc blanc.",
            "Un parfum floral et chaleureux : rose de Damas en tête, cœur d'ambre et fond de musc blanc.",
            79.000m, 8,
            new V("30 ml", null, null, 8),
            new V("50 ml", null, null, 6, 119.000m),
            new V("100 ml", null, null, 0, 169.000m));

        // 7 = Accessoires
        Add(7, "Pinceau Kabuki", "Pour un teint parfaitement fondu.",
            "Un pinceau dense aux poils doux, idéal pour appliquer poudre ou fond de teint avec précision.",
            22.000m, 15,
            new V("Standard", null, null, 40));

        Add(7, "Éponge à maquillage", "Lavable et réutilisable.",
            "Une éponge biseautée qui épouse les contours du visage. Humidifiez-la pour un fini naturel.",
            9.900m, 18,
            new V("Rose", "Rose", "#F4B6C2", 60),
            new V("Beige", "Beige", "#E8CBB0", 45));

        // 1 = Maquillage
        Add(1, "Coffret Maquillage Essentiel", "L'essentiel pour débuter.",
            "Un coffret réunissant les indispensables du maquillage du quotidien. Édition limitée.",
            89.000m, 0.5,
            new V("Standard", null, null, 0));

        // Produit inactif : ne doit jamais apparaître au catalogue.
        AddFull(2, "Produit archivé (démo)", "Ne doit pas être visible.",
            "Ce produit est désactivé : il sert à vérifier que le catalogue masque les produits inactifs.",
            10.000m, 30, false, [new V("Standard", null, null, 10)]);

        return list;
    }
}
