using Shiny.Web.ViewModels.Chatbot;

namespace Shiny.Web.Services.Chatbot;

public interface IChatbotService
{
    /// <param name="firstName">Prénom vérifié côté serveur pour un client connecté, sinon null (visiteur).</param>
    Task<ChatResponseViewModel> AskAsync(ChatRequestViewModel request, string? firstName, CancellationToken ct = default);
}
