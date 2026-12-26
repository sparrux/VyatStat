using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using VyatStat.Identity.Application.Features.Invites.Commands.GenerateInviteCode;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.FunctionalTests.Identity;

// Requests to the Identity endpoints shared by the tests.
static class IdentityApi
{
    public const string Password = "Secret1!";

    public static readonly Uri Antiforgery = new("/api/auth/antiforgery", UriKind.Relative);
    public static readonly Uri Register = new("/api/auth/register", UriKind.Relative);
    public static readonly Uri Login = new("/api/auth/login", UriKind.Relative);
    public static readonly Uri Logout = new("/api/auth/logout", UriKind.Relative);
    public static readonly Uri Me = new("/api/users/me", UriKind.Relative);
    public static readonly Uri ChangePassword = new("/api/users/me/change-password", UriKind.Relative);

    static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public static string NewLogin() => $"user_{Guid.CreateVersion7():N}";

    public static object RegistrationForm(string inviteCode, string login) =>
        new { inviteCode, login, password = Password, email = (string?)null };

    // What the CLI command does on the server.
    public static async Task<string> GenerateInviteCode(this WebApplicationFactory<Program> host)
    {
        await using var scope = host.Services.CreateAsyncScope();
        var handler = scope.ServiceProvider.GetRequiredService<ICommandHandler<GenerateInviteCodeCommand, string>>();
        return (await handler.Handle(new GenerateInviteCodeCommand(), Cancellation)).Value;
    }

    // A client that got the CSRF cookies like the frontend does on startup.
    public static async Task<HttpClient> CreateCsrfClient(
        this WebApplicationFactory<Program> host,
        CookieContainer? cookies = null)
    {
        var client = host.CreateBrowserClient(cookies);
        using var response = await client.GetAsync(Antiforgery, Cancellation);
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        return client;
    }

    // Registers a new user with a nickname; the client is signed in after it.
    public static async Task<string> RegisterNewUser(this WebApplicationFactory<Program> host, HttpClient client)
    {
        var login = await host.RegisterWithoutNickname(client);
        using var response = await client.PutAsJsonAsync(Me, new { nickname = "Тестер" }, Cancellation);
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        return login;
    }

    // Only the first step of the registration.
    public static async Task<string> RegisterWithoutNickname(
        this WebApplicationFactory<Program> host,
        HttpClient client)
    {
        var login = NewLogin();
        var code = await host.GenerateInviteCode();
        using var response = await client.PostAsJsonAsync(Register, RegistrationForm(code, login), Cancellation);
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        return login;
    }

    public static Task<HttpResponseMessage> LogIn(this HttpClient client, string login, string password = Password) =>
        client.PostAsJsonAsync(Login, new { login, password }, Cancellation);

    public static async Task<HttpStatusCode> StatusOfMe(this HttpClient client)
    {
        using var response = await client.GetAsync(Me, Cancellation);
        return response.StatusCode;
    }

    public static async Task<JsonElement> ReadJson(this HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>(Cancellation);

    public static async Task<string?> ReadErrorCode(this HttpResponseMessage response) =>
        (await response.ReadJson()).GetProperty("code").GetString();

    // The items of "errors" in a validation response as "field:code".
    public static async Task<List<string>> ReadFieldErrors(this HttpResponseMessage response) =>
        [.. (await response.ReadJson()).GetProperty("errors").EnumerateArray()
            .Select(error => $"{error.GetProperty("field").GetString()}:{error.GetProperty("code").GetString()}")];
}
