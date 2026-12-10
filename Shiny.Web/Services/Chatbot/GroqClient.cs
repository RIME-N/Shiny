using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;

namespace Shiny.Web.Services.Chatbot;

/// <summary>
/// Appelle l'API compatible OpenAI de Groq (POST {BaseUrl}/chat/completions).
/// La clé n'est lue que sur le serveur et n'est jamais journalisée ni renvoyée au navigateur.
/// </summary>
public sealed class GroqClient(HttpClient http, IOptions<GroqOptions> options, ILogger<GroqClient> logger) : IGroqClient
{
    public async Task<GroqResult> CompleteAsync(IReadOnlyList<GroqMessage> messages, CancellationToken ct = default)
    {
        var o = options.Value;

        if (string.IsNullOrWhiteSpace(o.ApiKey) || string.IsNullOrWhiteSpace(o.Model))
        {
            logger.LogWarning("Chatbot : Groq:ApiKey ou Groq:Model n'est pas configuré.");
            return GroqResult.Fail(GroqFailure.NotConfigured);
        }

        // La clé ne part que vers une adresse https valide.
        if (!Uri.TryCreate(o.BaseUrl?.TrimEnd('/') + "/chat/completions", UriKind.Absolute, out var uri)
            || uri.Scheme != Uri.UriSchemeHttps)
        {
            logger.LogWarning("Chatbot : Groq:BaseUrl invalide (https obligatoire).");
            return GroqResult.Fail(GroqFailure.NotConfigured);
        }

        var body = new ChatCompletionRequest
        {
            Model = o.Model.Trim(),
            Messages = messages.Select(m => new ChatCompletionMessage { Role = m.Role, Content = m.Content }).ToList(),
            Temperature = o.Temperature,
            MaxCompletionTokens = o.MaxCompletionTokens
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, uri) { Content = JsonContent.Create(body) };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", o.ApiKey.Trim());

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(Math.Max(5, o.TimeoutSeconds)));

        try
        {
            using var response = await http.SendAsync(request, timeout.Token);

            if (response.StatusCode == HttpStatusCode.TooManyRequests)
            {
                logger.LogWarning("Chatbot : Groq a répondu 429 (limite de débit ou quota atteint).");
                return GroqResult.Fail(GroqFailure.RateLimited);
            }

            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            {
                logger.LogError("Chatbot : Groq a refusé la clé API ({Status}).", (int)response.StatusCode);
                return GroqResult.Fail(GroqFailure.Unauthorized);
            }

            if (!response.IsSuccessStatusCode)
            {
                // Seul le code HTTP est journalisé : jamais le contenu des messages.
                logger.LogWarning("Chatbot : Groq a répondu {Status}.", (int)response.StatusCode);
                return GroqResult.Fail(GroqFailure.Unavailable);
            }

            var payload = await response.Content.ReadFromJsonAsync<ChatCompletionResponse>(cancellationToken: timeout.Token);
            var text = payload?.Choices?.FirstOrDefault()?.Message?.Content?.Trim();

            return string.IsNullOrWhiteSpace(text)
                ? GroqResult.Fail(GroqFailure.InvalidResponse)
                : GroqResult.Ok(text);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw; // le client a quitté la page : rien à répondre
        }
        catch (OperationCanceledException)
        {
            logger.LogWarning("Chatbot : délai dépassé en appelant Groq.");
            return GroqResult.Fail(GroqFailure.Unavailable);
        }
        catch (JsonException)
        {
            return GroqResult.Fail(GroqFailure.InvalidResponse);
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning("Chatbot : Groq injoignable ({Message}).", ex.GetType().Name);
            return GroqResult.Fail(GroqFailure.Unavailable);
        }
    }

    private sealed class ChatCompletionRequest
    {
        [JsonPropertyName("model")] public string Model { get; set; } = "";
        [JsonPropertyName("messages")] public List<ChatCompletionMessage> Messages { get; set; } = [];
        [JsonPropertyName("temperature")] public double Temperature { get; set; }
        [JsonPropertyName("max_completion_tokens")] public int MaxCompletionTokens { get; set; }
    }

    private sealed class ChatCompletionMessage
    {
        [JsonPropertyName("role")] public string Role { get; set; } = "";
        [JsonPropertyName("content")] public string? Content { get; set; }
    }

    private sealed class ChatCompletionResponse
    {
        [JsonPropertyName("choices")] public List<Choice>? Choices { get; set; }
    }

    private sealed class Choice
    {
        [JsonPropertyName("message")] public ChatCompletionMessage? Message { get; set; }
    }
}
