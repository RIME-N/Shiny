using System.Reflection;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Shiny.Web.Controllers;
using Shiny.Web.Services.Chatbot;
using Shiny.Web.ViewModels.Chatbot;

namespace Shiny.Web.Tests;

public class ChatbotControllerTests
{
    private sealed class SpyService : IChatbotService
    {
        public string? FirstName { get; private set; } = "(non appelé)";

        public Task<ChatResponseViewModel> AskAsync(ChatRequestViewModel request, string? firstName, CancellationToken ct = default)
        {
            FirstName = firstName;
            return Task.FromResult(ChatResponseViewModel.Success("ok", []));
        }
    }

    private static ChatbotController Create(SpyService spy, ClaimsPrincipal user)
        => new(spy) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = user } } };

    [Fact]
    public async Task Visiteur_non_connecte_peut_utiliser_le_chatbot()
    {
        var spy = new SpyService();
        var result = await Create(spy, new ClaimsPrincipal(new ClaimsIdentity())).Send(new ChatRequestViewModel { Message = "Bonjour" }, default);

        Assert.IsType<OkObjectResult>(result);
        Assert.Null(spy.FirstName);
    }

    [Fact]
    public async Task Client_connecte_est_identifie_par_le_cookie_pas_par_le_corps()
    {
        var spy = new SpyService();
        var identity = new ClaimsIdentity([new Claim(ClaimTypes.GivenName, "Amira"), new Claim(ClaimTypes.NameIdentifier, "u1")], "test");

        var result = await Create(spy, new ClaimsPrincipal(identity)).Send(new ChatRequestViewModel { Message = "Bonjour" }, default);

        Assert.IsType<OkObjectResult>(result);
        Assert.Equal("Amira", spy.FirstName);
    }

    [Fact]
    public async Task Corps_absent_donne_400()
    {
        var result = await Create(new SpyService(), new ClaimsPrincipal(new ClaimsIdentity())).Send(null, default);
        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public void Action_ouverte_a_tous_mais_protegee_csrf_et_limitee()
    {
        var type = typeof(ChatbotController);
        var action = type.GetMethod(nameof(ChatbotController.Send))!;

        Assert.Null(type.GetCustomAttribute<AuthorizeAttribute>());
        Assert.Null(action.GetCustomAttribute<AuthorizeAttribute>());
        Assert.NotNull(action.GetCustomAttribute<ValidateAntiForgeryTokenAttribute>());
        Assert.NotNull(action.GetCustomAttribute<EnableRateLimitingAttribute>());
        Assert.NotNull(action.GetCustomAttribute<RequestSizeLimitAttribute>());
        Assert.NotNull(action.GetCustomAttribute<HttpPostAttribute>());
    }
}
