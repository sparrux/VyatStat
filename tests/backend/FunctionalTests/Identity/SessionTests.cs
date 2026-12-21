using System.Net;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using VyatStat.Identity.Api;
using VyatStat.Identity.Infrastructure.Models;

namespace VyatStat.FunctionalTests.Identity;

// Login, logout, the session cookie and the lockout through the real host (ADR-021).
public sealed class SessionTests(DevelopmentApiFactory api) : IClassFixture<DevelopmentApiFactory>
{
    const string InvalidCredentials = "Identity.Session.InvalidCredentials";

    static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task NewUser_Registering_IsSignedIn()
    {
        // Given
        using var client = await api.CreateCsrfClient();
        var login = await api.RegisterNewUser(client);

        // When
        using var response = await client.GetAsync(IdentityApi.Me, Cancellation);

        // Then
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var user = await response.ReadJson();
        user.GetProperty("id").GetGuid().ShouldNotBe(Guid.Empty);
        user.GetProperty("login").GetString().ShouldBe(login);
        user.GetProperty("nickname").GetString().ShouldBe("Тестер");
        user.GetProperty("email").GetString().ShouldBeNull();
    }

    [Fact]
    public async Task CorrectPassword_LoggingInInOtherLetterCase_StartsThirtyDaySession()
    {
        // Given
        var login = await RegisterUser();
        using var client = await api.CreateCsrfClient();

        // When
        using var response = await client.LogIn(login.ToUpperInvariant());

        // Then
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var cookie = response.Headers.GetValues("Set-Cookie")
            .Single(item => item.StartsWith(ServiceCollectionExtensions.SessionCookieName + "=", StringComparison.Ordinal))
            .ToLowerInvariant();
        cookie.ShouldContain("httponly");
        cookie.ShouldContain("secure");
        cookie.ShouldContain("samesite=strict");
        var expires = cookie.Split("; ").Single(part => part.StartsWith("expires=", StringComparison.Ordinal))["expires=".Length..];
        var lifetime = DateTimeOffset.Parse(expires, System.Globalization.CultureInfo.InvariantCulture) - TimeProvider.System.GetUtcNow();
        lifetime.ShouldBe(TimeSpan.FromDays(30), tolerance: TimeSpan.FromMinutes(5));
        (await StatusOfMe(client)).ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task WrongPassword_LoggingIn_ReturnsInvalidCredentials()
    {
        // Given
        var login = await RegisterUser();
        using var client = await api.CreateCsrfClient();

        // When
        using var response = await client.LogIn(login, "Wrong1!");

        // Then
        await ShouldBeInvalidCredentials(response);
        (await StatusOfMe(client)).ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task UnknownLogin_LoggingIn_ReturnsSameErrorAsWrongPassword()
    {
        // Given
        using var client = await api.CreateCsrfClient();

        // When
        using var response = await client.LogIn(IdentityApi.NewLogin());

        // Then
        await ShouldBeInvalidCredentials(response);
    }

    [Fact]
    public async Task EmptyForm_LoggingIn_ReturnsEveryFieldError()
    {
        // Given
        using var client = await api.CreateCsrfClient();

        // When
        using var response = await client.LogIn(string.Empty, string.Empty);

        // Then
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.ReadJson()).GetProperty("errors").EnumerateArray()
            .Select(error => $"{error.GetProperty("field").GetString()}:{error.GetProperty("code").GetString()}")
            .ShouldBe(["login:Identity.Login.Required", "password:Identity.Password.Required"], ignoreOrder: true);
    }

    [Fact]
    public async Task NoCsrfToken_LoggingIn_ReturnsAntiforgeryProblem()
    {
        // Given
        var login = await RegisterUser();
        using var client = api.CreateBrowserClient();

        // When
        using var response = await client.LogIn(login);

        // Then
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await response.ReadErrorCode()).ShouldBe("Common.Antiforgery");
    }

    [Fact]
    public async Task FiveFailedAttempts_LoggingInWithCorrectPassword_ReturnsSameErrorForThirtyMinutes()
    {
        // Given
        var login = await RegisterUser();
        using var client = await api.CreateCsrfClient();
        await FailToLogIn(client, login, attempts: 5);

        // When
        using var response = await client.LogIn(login);

        // Then
        await ShouldBeInvalidCredentials(response);
        var lockoutEnd = await WithUser(login, (users, user) => users.GetLockoutEndDateAsync(user));
        (lockoutEnd!.Value - TimeProvider.System.GetUtcNow())
            .ShouldBe(TimeSpan.FromMinutes(30), tolerance: TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task EndedLockout_LoggingInWithCorrectPassword_StartsSession()
    {
        // Given
        var login = await RegisterUser();
        using var client = await api.CreateCsrfClient();
        await FailToLogIn(client, login, attempts: 5);
        await WithUser(login, (users, user) =>
            users.SetLockoutEndDateAsync(user, TimeProvider.System.GetUtcNow().AddSeconds(-1)));

        // When
        using var response = await client.LogIn(login);

        // Then
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task SuccessfulLoginBetweenFailures_LoggingIn_CountsAttemptsAgain()
    {
        // Given
        var login = await RegisterUser();
        using var client = await api.CreateCsrfClient();
        await FailToLogIn(client, login, attempts: 4);
        using var success = await client.LogIn(login);
        success.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        await FailToLogIn(client, login, attempts: 4);

        // When
        using var response = await client.LogIn(login);

        // Then
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task SignedInUser_LoggingOut_EndsSessionAndAllowsNewLogin()
    {
        // Given
        using var client = await api.CreateCsrfClient();
        var login = await api.RegisterNewUser(client);

        // When
        using var response = await client.PostAsync(IdentityApi.Logout, content: null, Cancellation);

        // Then
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await StatusOfMe(client)).ShouldBe(HttpStatusCode.Unauthorized);
        // The logout response has replaced the CSRF token: no new request for it is needed.
        using var secondLogin = await client.LogIn(login);
        secondLogin.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task NoSession_RequestingProtectedEndpoint_ReturnsUnauthorizedProblemWithoutRedirect()
    {
        // Given
        using var client = await api.CreateCsrfClient();

        // When
        using var me = await client.GetAsync(IdentityApi.Me, Cancellation);
        using var logout = await client.PostAsync(IdentityApi.Logout, content: null, Cancellation);

        // Then
        foreach (var response in new[] { me, logout })
        {
            response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
            response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
            (await response.ReadErrorCode()).ShouldBe("Common.Unauthorized");
        }
    }

    [Fact]
    public async Task RestartedHost_RequestingCurrentUser_KeepsSession()
    {
        // Given
        var cookies = new CookieContainer();
        using var client = await api.CreateCsrfClient(cookies);
        await api.RegisterNewUser(client);
        // Another host on the same database: it has only the stored Data Protection keys.
        await using var restarted = api.WithWebHostBuilder(_ => { });
        using var newClient = restarted.CreateBrowserClient(cookies);

        // When
        var status = await StatusOfMe(newClient);

        // Then
        status.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task ChangedSecurityStamp_RequestingCurrentUser_ReturnsUnauthorized()
    {
        // Given
        await using var host = api.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.Configure<SecurityStampValidatorOptions>(options => options.ValidationInterval = TimeSpan.Zero)));
        using var client = await host.CreateCsrfClient();
        var login = await host.RegisterNewUser(client);
        (await StatusOfMe(client)).ShouldBe(HttpStatusCode.OK);
        await WithUser(login, (users, user) => users.UpdateSecurityStampAsync(user));

        // When
        var status = await StatusOfMe(client);

        // Then
        status.ShouldBe(HttpStatusCode.Unauthorized);
    }

    // The user is registered by another client, so the client of the test has no session.
    async Task<string> RegisterUser()
    {
        using var client = await api.CreateCsrfClient();
        return await api.RegisterNewUser(client);
    }

    async Task<TResult> WithUser<TResult>(string login, Func<UserManager<User>, User, Task<TResult>> action)
    {
        await using var scope = api.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
        var user = await users.FindByNameAsync(login);
        return await action(users, user.ShouldNotBeNull());
    }

    static async Task FailToLogIn(HttpClient client, string login, int attempts)
    {
        for (var attempt = 0; attempt < attempts; attempt++)
        {
            using var response = await client.LogIn(login, "Wrong1!");
            await ShouldBeInvalidCredentials(response);
        }
    }

    static async Task ShouldBeInvalidCredentials(HttpResponseMessage response)
    {
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await response.ReadErrorCode()).ShouldBe(InvalidCredentials);
    }

    static async Task<HttpStatusCode> StatusOfMe(HttpClient client)
    {
        using var response = await client.GetAsync(IdentityApi.Me, Cancellation);
        return response.StatusCode;
    }
}
