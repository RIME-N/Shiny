using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Shiny.Web.Data;
using Shiny.Web.Models;
using Shiny.Web.Models.Entities;
using Shiny.Web.Services.Catalog;
using Shiny.Web.Services.Pricing;
using Shiny.Web.ViewModels.Chatbot;

namespace Shiny.Web.Services.Chatbot;

/// <summary>
/// RAG simple : cherche les produits visibles (mêmes règles que le catalogue public), calcule les prix soldés
/// avec <see cref="IPriceService"/> et produit un court texte « DONNÉES CATALOGUE ». Aucune donnée privée.
/// </summary>
public sealed class ChatbotContextService(
    ApplicationDbContext db,
    IPriceService prices,
    IOptions<ChatbotOptions> options,
    TimeProvider clock) : IChatbotContextService
{
    private const int PerTermLimit = 30;
    private const int MaxVariantsShown = 6;
    private const int MaxCategories = 15;
    private const int DescriptionLength = 160;

    public async Task<ChatbotContext> BuildAsync(string userMessage, CancellationToken ct = default)
    {
        var maxProducts = Math.Clamp(options.Value.MaxProducts, 1, 8);
        var today = PriceRules.Today(clock.GetUtcNow());

        var categories = await db.Categories.AsNoTracking()
            .Where(c => c.IsActive)
            .OrderBy(c => c.Name)
            .Select(c => c.Name)
            .Take(MaxCategories)
            .ToListAsync(ct);

        var sb = new StringBuilder();
        sb.AppendLine("DONNÉES CATALOGUE (source : base SHINY, vérifiées ; prix en DT ; date du jour : " + today.ToString("yyyy-MM-dd") + ")");
        sb.AppendLine("Catégories : " + (categories.Count == 0 ? "aucune" : string.Join(", ", categories)));

        var terms = ChatbotRules.ExtractTerms(userMessage);
        if (terms.Count == 0)
        {
            sb.AppendLine("Aucune recherche de produit n'a été faite pour ce message.");
            return new ChatbotContext(sb.ToString(), []);
        }

        var filter = new CatalogFilter { Today = today, MaxPrice = ChatbotRules.ExtractMaxPrice(userMessage) };
        var visible = CatalogQuery.Apply(db.Products.AsNoTracking(), filter);

        // Un petit nombre de requêtes (un mot = une requête) ; les produits qui contiennent le plus de mots passent en premier.
        var score = new Dictionary<int, int>();
        foreach (var term in terms)
        {
            var t = term;
            var ids = await visible
                .Where(p => p.Name.Contains(t)
                            || (p.ShortDescription != null && p.ShortDescription.Contains(t))
                            || p.Description.Contains(t)
                            || p.Category!.Name.Contains(t))
                .Select(p => p.Id)
                .Take(PerTermLimit)
                .ToListAsync(ct);

            foreach (var id in ids)
            {
                score[id] = score.GetValueOrDefault(id) + 1;
            }
        }

        var topIds = score.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key)
            .Take(maxProducts).Select(kv => kv.Key).ToList();

        if (topIds.Count == 0)
        {
            sb.AppendLine("Recherche pour « " + string.Join(" ", terms) + " »"
                          + (filter.MaxPrice is { } cap ? " (budget max " + Money.Format(cap) + ")" : "")
                          + " : AUCUN produit du catalogue ne correspond.");
            return new ChatbotContext(sb.ToString(), []);
        }

        var products = await db.Products.AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.Variants.Where(v => v.IsActive))
            .Where(p => topIds.Contains(p.Id))
            .ToListAsync(ct);
        products = products.OrderBy(p => topIds.IndexOf(p.Id)).ToList();

        var discounts = await prices.GetActiveDiscountsAsync(products.Select(p => p.Id), ct);

        sb.AppendLine("Produits correspondants (" + products.Count + " au maximum, ne présente que ceux-ci) :");
        var cards = new List<ChatProductCard>();

        foreach (var p in products)
        {
            discounts.TryGetValue(p.Id, out var discount);
            var regular = PriceRules.Round(p.BasePrice);
            var shown = discount?.Apply(p.BasePrice) ?? regular;
            var inStock = p.Variants.Any(v => v.StockQuantity > 0);

            sb.Append("- ").Append(p.Name)
              .Append(" | catégorie : ").Append(p.Category?.Name)
              .Append(" | prix : ").Append(Money.Format(shown));
            if (discount is not null && shown < regular)
            {
                sb.Append(" (en promotion, au lieu de ").Append(Money.Format(regular)).Append(')');
            }

            sb.Append(" | stock : ").Append(inStock ? "disponible" : "rupture");

            if (p.Variants.Count > 0)
            {
                sb.Append(" | variantes : ");
                sb.Append(string.Join("; ", p.Variants.OrderBy(v => v.Id).Take(MaxVariantsShown).Select(v =>
                    {
                        var label = string.IsNullOrWhiteSpace(v.ColorName) ? v.VariantName : v.VariantName + " (" + v.ColorName + ")";
                        var own = v.VariantPrice is { } vp ? " " + Money.Format(discount?.Apply(vp) ?? PriceRules.Round(vp)) : "";
                        return label + own + (v.StockQuantity > 0 ? " dispo" : " rupture");
                    })));
            }

            var text = p.ShortDescription;
            if (string.IsNullOrWhiteSpace(text))
            {
                text = p.Description;
            }

            text = ChatbotRules.Clean(text);
            if (text.Length > 0)
            {
                sb.Append(" | description : ").Append(text.Length > DescriptionLength ? text[..DescriptionLength] + "…" : text);
            }

            sb.AppendLine();

            cards.Add(new ChatProductCard
            {
                Id = p.Id,
                Name = p.Name,
                Price = Money.Format(shown),
                OldPrice = discount is not null && shown < regular ? Money.Format(regular) : null,
                ImageUrl = ProductImageUrl.Resolve(p.MainImageUrl, p.CategoryId),
                Url = "/Catalog/Details/" + p.Id,
                InStock = inStock
            });
        }

        return new ChatbotContext(sb.ToString(), cards);
    }
}
