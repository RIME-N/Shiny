using System.Security.Claims;
using System.Threading.RateLimiting;
using Shiny.Web.Services.Chatbot;
using Shiny.Web.ViewModels.Chatbot;

namespace Shiny.Web.Extensions;

/// <summary>Chatbot Shiny Beauty Assistant (Groq) : services, limitation de débit et jeton CSRF, regroupés pour garder Program.cs court.</summary>
public static class ChatbotExtensions
{
    public const string RateLimitPolicy = "chatbot";
    public const string CsrfHeader = "X-CSRF-TOKEN";

    public static IServiceCollection AddShinyChatbot(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<GroqOptions>(configuration.GetSection(GroqOptions.SectionName));
        services.Configure<ChatbotOptions>(configuration.GetSection(ChatbotOptions.SectionName));

        // IHttpClientFactory : client typé, la clé est ajoutée à chaque requête côté serveur uniquement.
        services.AddHttpClient<IGroqClient, GroqClient>(client => client.Timeout = Timeout.InfiniteTimeSpan);

        services.AddScoped<IChatbotContextService, ChatbotContextService>();
        services.AddScoped<IChatbotService, ChatbotService>();

        // Le JavaScript (fetch) envoie le jeton anti-CSRF dans cet en-tête ; les formulaires existants ne changent pas.
        services.AddAntiforgery(options => options.HeaderName = CsrfHeader);

        var perMinute = Math.Max(1, configuration.GetValue("Chatbot:RequestsPerMinute", new ChatbotOptions().RequestsPerMinute));

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            // Par client connecté, sinon par adresse IP (derrière un proxy, activer les en-têtes transférés).
            options.AddPolicy(RateLimitPolicy, context =>
            {
                var key = context.User.FindFirstValue(ClaimTypes.NameIdentifier)
                          ?? context.Connection.RemoteIpAddress?.ToString()
                          ?? "anonyme";

                return RateLimitPartition.GetFixedWindowLimiter("chatbot:" + key, _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = perMinute,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0
                });
            });

            options.OnRejected = async (context, ct) =>
            {
                context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                await context.HttpContext.Response.WriteAsJsonAsync(
                    ChatResponseViewModel.Failure("Vous écrivez très vite : patientez quelques secondes avant de renvoyer un message."), ct);
            };
        });

        return services;
    }
}
