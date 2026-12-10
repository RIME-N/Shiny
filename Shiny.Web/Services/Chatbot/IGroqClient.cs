namespace Shiny.Web.Services.Chatbot;

public sealed record GroqMessage(string Role, string Content);

public enum GroqFailure
{
    None,
    NotConfigured,   // clé ou modèle absent
    Unauthorized,    // 401 / 403 : clé invalide
    RateLimited,     // 429 : quota ou débit dépassé
    Unavailable,     // réseau, délai dépassé, 5xx
    InvalidResponse  // réponse vide ou illisible
}

public sealed record GroqResult(string? Content, GroqFailure Failure)
{
    public bool Succeeded => Failure == GroqFailure.None;
    public static GroqResult Ok(string content) => new(content, GroqFailure.None);
    public static GroqResult Fail(GroqFailure failure) => new(null, failure);
}

/// <summary>Seul point de contact avec Groq. Ne lève jamais d'exception : retourne un échec typé.</summary>
public interface IGroqClient
{
    Task<GroqResult> CompleteAsync(IReadOnlyList<GroqMessage> messages, CancellationToken ct = default);
}
