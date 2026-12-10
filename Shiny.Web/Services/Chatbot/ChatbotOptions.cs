namespace Shiny.Web.Services.Chatbot;

/// <summary>
/// Section « Groq » : la clé n'est JAMAIS dans appsettings.json (User Secrets en développement,
/// variable d'environnement Groq__ApiKey en production). Le modèle est configurable : aucun modèle n'est imposé.
/// </summary>
public sealed class GroqOptions
{
    public const string SectionName = "Groq";

    public string? ApiKey { get; set; }
    public string BaseUrl { get; set; } = "https://api.groq.com/openai/v1";

    /// <summary>Identifiant du modèle, à vérifier dans la console Groq (https://console.groq.com/docs/models).</summary>
    public string? Model { get; set; }

    public int TimeoutSeconds { get; set; } = 30;
    public int MaxCompletionTokens { get; set; } = 500;
    public double Temperature { get; set; } = 0.4;
}

/// <summary>Section « Chatbot » : toutes les limites sont côté serveur et modifiables sans recompiler.</summary>
public sealed class ChatbotOptions
{
    public const string SectionName = "Chatbot";

    /// <summary>Longueur maximale d'un message du client.</summary>
    public int MaxMessageLength { get; set; } = 500;

    /// <summary>Nombre maximal de messages précédents envoyés au modèle (l'historique du navigateur n'est jamais cru).</summary>
    public int MaxHistoryMessages { get; set; } = 8;

    public int MaxHistoryMessageLength { get; set; } = 800;

    /// <summary>Produits envoyés au modèle et affichés en cartes.</summary>
    public int MaxProducts { get; set; } = 4;

    /// <summary>Limite par client connecté (ou par adresse IP pour un visiteur) et par minute.</summary>
    public int RequestsPerMinute { get; set; } = 10;
}
