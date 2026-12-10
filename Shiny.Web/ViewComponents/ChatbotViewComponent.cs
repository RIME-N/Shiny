using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Shiny.Web.Extensions;
using Shiny.Web.Services.Chatbot;

namespace Shiny.Web.ViewComponents;

public sealed record ChatbotWidgetModel(string CsrfToken, string CsrfHeader, int MaxMessageLength, string SendUrl);

/// <summary>Widget flottant « Shiny Beauty Assistant » : inclus une seule fois dans le layout public.</summary>
public class ChatbotViewComponent(IAntiforgery antiforgery, IOptions<ChatbotOptions> options) : ViewComponent
{
    public IViewComponentResult Invoke()
    {
        var tokens = antiforgery.GetAndStoreTokens(HttpContext);
        return View(new ChatbotWidgetModel(
            tokens.RequestToken ?? string.Empty,
            ChatbotExtensions.CsrfHeader,
            options.Value.MaxMessageLength,
            Url.Action("Send", "Chatbot") ?? "/Chatbot/Send"));
    }
}
