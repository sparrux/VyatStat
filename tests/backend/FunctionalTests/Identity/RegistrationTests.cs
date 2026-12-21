using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using VyatStat.Identity.Application.Features.Invites.Commands.GenerateInviteCode;
using VyatStat.Kernel.Api.Antiforgery;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.FunctionalTests.Identity;

// Registration by the invite link through the real host: CSRF token, invite code, validation, login uniqueness.
public sealed class RegistrationTests(DevelopmentApiFactory api) : IClassFixture<DevelopmentApiFactory>
{
    static readonly Uri _antiforgery = new("/api/auth/antiforgery", UriKind.Relative);
    static readonly Uri _register = new("/api/auth/register", UriKind.Relative);

    static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task AntiforgeryEndpoint_Requesting_SetsBothTokenCookies()
    {
        // Given
        using var client = api.CreateBrowserClient();

        // When
        using var response = await client.GetAsync(_antiforgery, Cancellation);

        // Then
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var cookies = response.Headers.GetValues("Set-Cookie").ToList();
        cookies.ShouldContain(cookie => cookie.StartsWith(AntiforgeryTokens.CookieName + "=", StringComparison.Ordinal)
            && cookie.Contains("httponly", StringComparison.OrdinalIgnoreCase));
        cookies.ShouldContain(cookie => cookie.StartsWith(AntiforgeryTokens.RequestTokenCookieName + "=", StringComparison.Ordinal)
            && !cookie.Contains("httponly", StringComparison.OrdinalIgnoreCase)
            && cookie.Contains("secure", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task NoCsrfToken_Registering_ReturnsAntiforgeryProblem()
    {
        // Given
        using var client = api.CreateBrowserClient();
        var code = await GenerateInviteCode();

        // When
        using var response = await client.PostAsJsonAsync(_register, Form(code, NewLogin()), Cancellation);

        // Then
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await ErrorCode(response)).ShouldBe("Common.Antiforgery");
    }

    [Fact]
    public async Task CurrentInviteCode_Registering_ReturnsNoContent()
    {
        // Given
        using var client = await CsrfClient();
        var code = await GenerateInviteCode();

        // When
        using var response = await Post(client, Form(code, NewLogin()));

        // Then
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task ReplacedInviteCode_Registering_ReturnsInviteInvalid()
    {
        // Given
        using var client = await CsrfClient();
        var oldCode = await GenerateInviteCode();
        await GenerateInviteCode();

        // When
        using var response = await Post(client, Form(oldCode, NewLogin()));

        // Then
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await ErrorCode(response)).ShouldBe("Identity.Registration.InviteInvalid");
    }

    [Fact]
    public async Task LoginTakenInOtherLetterCase_Registering_ReturnsLoginTaken()
    {
        // Given
        using var client = await CsrfClient();
        var code = await GenerateInviteCode();
        var login = NewLogin();
        using var first = await Post(client, Form(code, login));

        // When
        using var response = await Post(client, Form(code, login.ToUpperInvariant()));

        // Then
        first.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await ErrorCode(response)).ShouldBe("Identity.Login.Taken");
    }

    [Fact]
    public async Task InvalidForm_Registering_ReturnsEveryFieldError()
    {
        // Given
        using var client = await CsrfClient();
        var code = await GenerateInviteCode();
        var form = new { inviteCode = code, login = "ab", password = "Secret1!", nickname = "Ёж★", email = "nope" };

        // When
        using var response = await Post(client, form);

        // Then
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        using var body = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(Cancellation), cancellationToken: Cancellation);
        body.RootElement.GetProperty("code").GetString().ShouldBe("Common.Validation");
        body.RootElement.GetProperty("errors").EnumerateArray()
            .Select(error => $"{error.GetProperty("field").GetString()}:{error.GetProperty("code").GetString()}")
            .ShouldBe(
                ["login:Identity.Login.TooShort", "nickname:Identity.Nickname.InvalidCharacters", "email:Identity.Email.Invalid"],
                ignoreOrder: true);
    }

    static string NewLogin() => $"user_{Guid.CreateVersion7():N}"[..20];

    static object Form(string inviteCode, string login) =>
        new { inviteCode, login, password = "Secret1!", nickname = "Тестер", email = (string?)null };

    // What the CLI command does on the server.
    async Task<string> GenerateInviteCode()
    {
        await using var scope = api.Services.CreateAsyncScope();
        var handler = scope.ServiceProvider.GetRequiredService<ICommandHandler<GenerateInviteCodeCommand, string>>();
        return (await handler.Handle(new GenerateInviteCodeCommand(), Cancellation)).Value;
    }

    // A client that got the CSRF cookies like the frontend does on startup; it sends the token header on every request.
    async Task<HttpClient> CsrfClient()
    {
        var client = api.CreateBrowserClient();
        using var response = await client.GetAsync(_antiforgery, Cancellation);
        var token = response.Headers.GetValues("Set-Cookie")
            .Single(cookie => cookie.StartsWith(AntiforgeryTokens.RequestTokenCookieName + "=", StringComparison.Ordinal))
            .Split(';')[0][(AntiforgeryTokens.RequestTokenCookieName.Length + 1)..];
        client.DefaultRequestHeaders.Add(AntiforgeryTokens.HeaderName, token);
        return client;
    }

    static Task<HttpResponseMessage> Post(HttpClient client, object form) =>
        client.PostAsJsonAsync(_register, form, Cancellation);

    static async Task<string?> ErrorCode(HttpResponseMessage response)
    {
        using var body = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(Cancellation), cancellationToken: Cancellation);
        return body.RootElement.GetProperty("code").GetString();
    }
}
