using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Shiny.Web.Extensions;
using Shiny.Web.Services.Chatbot;
using Shiny.Web.ViewModels.Chatbot;

namespace Shiny.Web.Controllers;

/// <summary>
/// Point d'entrée JSON du widget. Ouvert aux visiteurs et aux clients connectés (pas d'[Authorize]),
/// protégé par le jeton CSRF, une taille de corps limitée et une limitation de débit.
/// </summary>
public class ChatbotController(IChatbotService chatbot) : Controller
{
    [HttpPost("Chatbot/Send")]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting(ChatbotExtensions.RateLimitPolicy)]
    [RequestSizeLimit(32 * 1024)]
    public async Task<IActionResult> Send([FromBody] ChatRequestViewModel? request, CancellationToken ct)
    {
        if (request is null)
        {
            return BadRequest(ChatResponseViewModel.Failure(ChatbotService.EmptyMessage));
        }

        // L'identité vient du cookie vérifié par le serveur, jamais du corps de la requête.
        var firstName = User.Identity?.IsAuthenticated == true ? User.FindFirstValue(ClaimTypes.GivenName) : null;

        var response = await chatbot.AskAsync(request, firstName, ct);
        return response.Ok ? Ok(response) : StatusCode(StatusCodes.Status422UnprocessableEntity, response);
    }
}
