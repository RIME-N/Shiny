using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Shiny.Web.Data;
using Shiny.Web.Services.Chatbot;
using Shiny.Web.Services.Pricing;
using Shiny.Web.ViewModels.Chatbot;

namespace Shiny.Web.Tests;

/// <summary>Faux Groq : enregistre les messages reçus, ne fait aucun appel réseau.</summary>
internal sealed class FakeGroq(Func<GroqResult>? answer = null) : IGroqClient
{
    public List<IReadOnlyList<GroqMessage>> Calls { get; } = [];

    public Task<GroqResult> CompleteAsync(IReadOnlyList<GroqMessage> messages, CancellationToken ct = default)
    {
        Calls.Add(messages);
        return Task.FromResult(answer?.Invoke() ?? GroqResult.Ok("Réponse de test"));
    }
}

internal sealed class FakeContext(string text = "DONNÉES CATALOGUE test", IReadOnlyList<ChatProductCard>? cards = null) : IChatbotContextService
{
    public string? LastMessage { get; private set; }

    public Task<ChatbotContext> BuildAsync(string userMessage, CancellationToken ct = default)
    {
        LastMessage = userMessage;
        return Task.FromResult(new ChatbotContext(text, cards ?? []));
    }
}

internal sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
{
    public int Calls { get; private set; }
    public HttpRequestMessage? LastRequest { get; private set; }
    public string? LastRequestBody { get; private set; }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        Calls++;
        LastRequest = request;

        LastRequestBody = request.Content is null
            ? null
            : await request.Content.ReadAsStringAsync(cancellationToken);

        return respond(request);
    }
}

internal sealed class NoDiscounts : IPriceService
{
    public DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    public Task<IReadOnlyDictionary<int, ActiveDiscount>> GetActiveDiscountsAsync(IEnumerable<int> productIds, CancellationToken ct = default)
        => Task.FromResult<IReadOnlyDictionary<int, ActiveDiscount>>(new Dictionary<int, ActiveDiscount>());
}

internal static class Make
{
    public static ApplicationDbContext Db()
        => new(new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    public static IOptions<ChatbotOptions> Options(Action<ChatbotOptions>? tweak = null)
    {
        var o = new ChatbotOptions();
        tweak?.Invoke(o);
        return Microsoft.Extensions.Options.Options.Create(o);
    }

    public static ChatbotService Service(IGroqClient groq, IChatbotContextService? context = null, Action<ChatbotOptions>? tweak = null)
        => new(groq, context ?? new FakeContext(), Options(tweak),
            Microsoft.Extensions.Logging.Abstractions.NullLogger<ChatbotService>.Instance);

    public static GroqClient Groq(HttpMessageHandler handler, string? apiKey = "cle-de-test", string? model = "modele-de-test")
        => new(new HttpClient(handler),
            Microsoft.Extensions.Options.Options.Create(new GroqOptions { ApiKey = apiKey, Model = model }),
            Microsoft.Extensions.Logging.Abstractions.NullLogger<GroqClient>.Instance);
}
