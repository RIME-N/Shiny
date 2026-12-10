using Microsoft.Extensions.Options;
using Shiny.Web.ViewModels.Chatbot;

namespace Shiny.Web.Services.Chatbot;

/// <summary>
/// Orchestre une réponse : valide le message, nettoie l'historique, cherche dans le catalogue, appelle Groq,
/// puis traduit les échecs en messages clairs. Aucune action sur le panier, les favoris, les commandes ou les comptes.
/// </summary>
public sealed class ChatbotService(
    IGroqClient groq,
    IChatbotContextService context,
    IOptions<ChatbotOptions> options,
    ILogger<ChatbotService> logger) : IChatbotService
{
    public const string EmptyMessage = "Écrivez votre question avant d'envoyer.";
    public const string NotConfigured = "L'assistant n'est pas encore configuré. Merci de réessayer plus tard ou de nous écrire via la page Contact.";
    public const string RateLimited = "L'assistant reçoit beaucoup de demandes en ce moment. Patientez une minute puis réessayez.";
    public const string Unavailable = "L'assistant est momentanément indisponible. Réessayez dans un instant ou utilisez la page Contact.";
    public const string InvalidResponse = "Je n'ai pas pu formuler de réponse. Pouvez-vous reformuler votre question ?";

    public static string TooLong(int max) => $"Votre message est trop long (maximum {max} caractères).";

    public async Task<ChatResponseViewModel> AskAsync(ChatRequestViewModel request, string? firstName, CancellationToken ct = default)
    {
        var o = options.Value;

        switch (ChatbotRules.CheckMessage(request.Message, o.MaxMessageLength))
        {
            case MessageCheck.Empty:
                return ChatResponseViewModel.Failure(EmptyMessage);
            case MessageCheck.TooLong:
                return ChatResponseViewModel.Failure(TooLong(o.MaxMessageLength));
        }

        var message = ChatbotRules.Clean(request.Message);
        var history = ChatbotRules.BuildHistory(request.History, o);

        ChatbotContext catalog;
        try
        {
            catalog = await context.BuildAsync(message, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Jamais de réponse « de mémoire » sur les prix si le catalogue est injoignable.
            logger.LogError(ex, "Chatbot : lecture du catalogue impossible.");
            return ChatResponseViewModel.Failure(Unavailable);
        }

        var messages = new List<GroqMessage> { new("system", ChatbotPrompt.System) };
        if (!string.IsNullOrWhiteSpace(firstName))
        {
            messages.Add(new GroqMessage("system", "Client connecté (identité vérifiée par le site) : prénom « " + ChatbotRules.Clean(firstName) + " ». Tu n'as accès à aucune autre donnée de son compte."));
        }
        else
        {
            messages.Add(new GroqMessage("system", "Le client est un visiteur non connecté."));
        }

        messages.Add(new GroqMessage("system", catalog.Text));
        messages.AddRange(history);
        messages.Add(new GroqMessage("user", message));

        var result = await groq.CompleteAsync(messages, ct);

        return result.Failure switch
        {
            GroqFailure.None => ChatResponseViewModel.Success(result.Content!, catalog.Cards.ToList()),
            GroqFailure.RateLimited => ChatResponseViewModel.Failure(RateLimited),
            GroqFailure.NotConfigured or GroqFailure.Unauthorized => ChatResponseViewModel.Failure(NotConfigured),
            GroqFailure.InvalidResponse => ChatResponseViewModel.Failure(InvalidResponse),
            _ => ChatResponseViewModel.Failure(Unavailable)
        };
    }
}
