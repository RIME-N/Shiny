using Shiny.Web.ViewModels.Chatbot;

namespace Shiny.Web.Services.Chatbot;

/// <summary>Données du catalogue transmises au modèle (texte) et cartes affichées au client.</summary>
public sealed record ChatbotContext(string Text, IReadOnlyList<ChatProductCard> Cards);

public interface IChatbotContextService
{
    /// <summary>Recherche simple dans le catalogue réel (EF Core), limitée en nombre de produits et de champs.</summary>
    Task<ChatbotContext> BuildAsync(string userMessage, CancellationToken ct = default);
}
