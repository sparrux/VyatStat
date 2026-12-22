using System.Net;
using System.Net.Http.Json;
using VyatStat.Kernel.Api.Antiforgery;

namespace VyatStat.FunctionalTests.Identity;

// Registration by the invite link through the real host: CSRF token, invite code, validation, login uniqueness.
public sealed class RegistrationTests(DevelopmentApiFactory api) : IClassFixture<DevelopmentApiFactory>
{
    static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task AntiforgeryEndpoint_Requesting_SetsBothTokenCookies()
    {
        // Given
        using var client = api.CreateBrowserClient();

        // When
        using var response = await client.GetAsync(IdentityApi.Antiforgery, Cancellation);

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
        var code = await api.GenerateInviteCode();

        // When
        using var response = await client.PostAsJsonAsync(IdentityApi.Register, IdentityApi.RegistrationForm(code, IdentityApi.NewLogin()), Cancellation);

        // Then
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await response.ReadErrorCode()).ShouldBe("Common.Antiforgery");
    }

    [Fact]
    public async Task CurrentInviteCode_Registering_ReturnsNoContent()
    {
        // Given
        using var client = await api.CreateCsrfClient();
        var code = await api.GenerateInviteCode();

        // When
        using var response = await client.PostAsJsonAsync(IdentityApi.Register, IdentityApi.RegistrationForm(code, IdentityApi.NewLogin()), Cancellation);

        // Then
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task ReplacedInviteCode_Registering_ReturnsInviteInvalid()
    {
        // Given
        using var client = await api.CreateCsrfClient();
        var oldCode = await api.GenerateInviteCode();
        await api.GenerateInviteCode();

        // When
        using var response = await client.PostAsJsonAsync(IdentityApi.Register, IdentityApi.RegistrationForm(oldCode, IdentityApi.NewLogin()), Cancellation);

        // Then
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await response.ReadErrorCode()).ShouldBe("Identity.Registration.InviteInvalid");
    }

    [Fact]
    public async Task LoginTakenInOtherLetterCase_Registering_ReturnsLoginTaken()
    {
        // Given
        using var owner = await api.CreateCsrfClient();
        var login = await api.RegisterNewUser(owner);
        using var client = await api.CreateCsrfClient();
        var code = await api.GenerateInviteCode();

        // When
        using var response = await client.PostAsJsonAsync(IdentityApi.Register, IdentityApi.RegistrationForm(code, login.ToUpperInvariant()), Cancellation);

        // Then
        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await response.ReadErrorCode()).ShouldBe("Identity.Login.Taken");
        (await client.StatusOfMe()).ShouldBe(HttpStatusCode.Unauthorized);
    }

    // An empty form field means no email.
    [Theory]
    [InlineData("user@example.com", "user@example.com")]
    [InlineData("", null)]
    public async Task OptionalEmail_Registering_IsStoredUnlessEmpty(string email, string? expected)
    {
        // Given
        using var client = await api.CreateCsrfClient();
        var code = await api.GenerateInviteCode();
        var form = new
        {
            inviteCode = code,
            login = IdentityApi.NewLogin(),
            password = IdentityApi.Password,
            nickname = "Тестер",
            email,
        };

        // When
        using var response = await client.PostAsJsonAsync(IdentityApi.Register, form, Cancellation);

        // Then
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        using var me = await client.GetAsync(IdentityApi.Me, Cancellation);
        (await me.ReadJson()).GetProperty("email").GetString().ShouldBe(expected);
    }

    [Fact]
    public async Task InvalidForm_Registering_ReturnsEveryFieldError()
    {
        // Given
        using var client = await api.CreateCsrfClient();
        var code = await api.GenerateInviteCode();
        var form = new { inviteCode = code, login = "ab", password = "Secret1!", nickname = "Ёж★", email = "nope" };

        // When
        using var response = await client.PostAsJsonAsync(IdentityApi.Register, form, Cancellation);

        // Then
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var body = await response.ReadJson();
        body.GetProperty("code").GetString().ShouldBe("Common.Validation");
        body.GetProperty("errors").EnumerateArray()
            .Select(error => $"{error.GetProperty("field").GetString()}:{error.GetProperty("code").GetString()}")
            .ShouldBe(
                ["login:Identity.Login.TooShort", "nickname:Identity.Nickname.InvalidCharacters", "email:Identity.Email.Invalid"],
                ignoreOrder: true);
    }
}
