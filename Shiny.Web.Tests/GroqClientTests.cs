using System.Net;
using System.Text;
using Shiny.Web.Services.Chatbot;

namespace Shiny.Web.Tests;

public class GroqClientTests
{
    private static readonly GroqMessage[] Messages = [new("user", "Bonjour")];

    private static HttpResponseMessage Json(HttpStatusCode status, string body)
        => new(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    [Theory]
    [InlineData(null, "modele")]
    [InlineData("", "modele")]
    [InlineData("cle", null)]
    [InlineData("cle", " ")]
    public async Task Cle_ou_modele_absent_aucun_appel_reseau(string? key, string? model)
    {
        var handler = new StubHandler(_ => Json(HttpStatusCode.OK, "{}"));

        var result = await Make.Groq(handler, key, model).CompleteAsync(Messages);

        Assert.Equal(GroqFailure.NotConfigured, result.Failure);
        Assert.Equal(0, handler.Calls);
    }

    [Fact]
    public async Task Erreur_429_est_signalee()
    {
        var result = await Make.Groq(new StubHandler(_ => Json(HttpStatusCode.TooManyRequests, "{}"))).CompleteAsync(Messages);
        Assert.Equal(GroqFailure.RateLimited, result.Failure);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    public async Task Cle_refusee_est_signalee(HttpStatusCode status)
    {
        var result = await Make.Groq(new StubHandler(_ => Json(status, "{}"))).CompleteAsync(Messages);
        Assert.Equal(GroqFailure.Unauthorized, result.Failure);
    }

    [Fact]
    public async Task Erreur_reseau_ne_leve_pas_dexception()
    {
        var result = await Make.Groq(new StubHandler(_ => throw new HttpRequestException("réseau coupé"))).CompleteAsync(Messages);
        Assert.Equal(GroqFailure.Unavailable, result.Failure);
    }

    [Fact]
    public async Task Erreur_serveur_5xx_est_indisponible()
    {
        var result = await Make.Groq(new StubHandler(_ => Json(HttpStatusCode.BadGateway, "{}"))).CompleteAsync(Messages);
        Assert.Equal(GroqFailure.Unavailable, result.Failure);
    }

    [Theory]
    [InlineData("{\"choices\":[]}")]
    [InlineData("{\"choices\":[{\"message\":{\"content\":\"   \"}}]}")]
    [InlineData("pas du json")]
    public async Task Reponse_vide_ou_invalide(string body)
    {
        var result = await Make.Groq(new StubHandler(_ => Json(HttpStatusCode.OK, body))).CompleteAsync(Messages);
        Assert.Equal(GroqFailure.InvalidResponse, result.Failure);
    }

    [Fact]
    public async Task Reponse_valide_et_requete_conforme()
    {
        var handler = new StubHandler(_ => Json(HttpStatusCode.OK, "{\"choices\":[{\"message\":{\"role\":\"assistant\",\"content\":\" Bonjour ! \"}}]}"));

        var result = await Make.Groq(handler).CompleteAsync(Messages);

        Assert.True(result.Succeeded);
        Assert.Equal("Bonjour !", result.Content);
        Assert.Equal("https://api.groq.com/openai/v1/chat/completions", handler.LastRequest!.RequestUri!.ToString());
        Assert.Equal("Bearer cle-de-test", handler.LastRequest.Headers.Authorization!.ToString());
        var body = handler.LastRequestBody!;
        Assert.Contains("\"model\":\"modele-de-test\"", body);
        Assert.Contains("max_completion_tokens", body);
    }
}
