using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace VyatStat.FunctionalTests.Identity;

// Changing the nickname and the password of the signed-in user through the real host.
public sealed class ProfileTests(DevelopmentApiFactory api) : IClassFixture<DevelopmentApiFactory>
{
    const string NewPassword = "Changed2@";

    static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task SignedInUser_ChangingNickname_ReturnsNewNickname()
    {
        // Given
        using var client = await api.CreateCsrfClient();
        await api.RegisterNewUser(client);

        // When
        using var response = await client.PutAsJsonAsync(IdentityApi.Me, new { nickname = "Новый Ёж" }, Cancellation);

        // Then
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        using var me = await client.GetAsync(IdentityApi.Me, Cancellation);
        (await me.ReadJson()).GetProperty("nickname").GetString().ShouldBe("Новый Ёж");
    }

    [Fact]
    public async Task InvalidNickname_ChangingNickname_ReturnsFieldError()
    {
        // Given
        using var client = await api.CreateCsrfClient();
        await api.RegisterNewUser(client);

        // When
        using var response = await client.PutAsJsonAsync(IdentityApi.Me, new { nickname = "Ёж★" }, Cancellation);

        // Then
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.ReadFieldErrors()).ShouldBe(["nickname:Identity.Nickname.InvalidCharacters"]);
    }

    [Fact]
    public async Task CorrectCurrentPassword_ChangingPassword_OnlyNewPasswordLogsIn()
    {
        // Given
        using var client = await api.CreateCsrfClient();
        var login = await api.RegisterNewUser(client);

        // When
        using var response = await ChangePassword(client, IdentityApi.Password, NewPassword);

        // Then
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        using var other = await api.CreateCsrfClient();
        using var oldLogin = await other.LogIn(login);
        oldLogin.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        using var newLogin = await other.LogIn(login, NewPassword);
        newLogin.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task TwoSessions_ChangingPassword_EndsOnlyOtherSession()
    {
        // Given: the security stamp is checked on every request instead of once a minute
        await using var host = api.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.Configure<SecurityStampValidatorOptions>(options => options.ValidationInterval = TimeSpan.Zero)));
        using var client = await host.CreateCsrfClient();
        var login = await host.RegisterNewUser(client);
        using var other = await host.CreateCsrfClient();
        using var otherLogin = await other.LogIn(login);
        (await other.StatusOfMe()).ShouldBe(HttpStatusCode.OK);

        // When
        using var response = await ChangePassword(client, IdentityApi.Password, NewPassword);

        // Then
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await other.StatusOfMe()).ShouldBe(HttpStatusCode.Unauthorized);
        (await client.StatusOfMe()).ShouldBe(HttpStatusCode.OK);
        // The CSRF token is still valid too.
        using var update = await client.PutAsJsonAsync(IdentityApi.Me, new { nickname = "Ёж" }, Cancellation);
        update.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task WrongCurrentPassword_ChangingPassword_ReturnsFieldErrorAndKeepsPassword()
    {
        // Given
        using var client = await api.CreateCsrfClient();
        var login = await api.RegisterNewUser(client);

        // When
        using var response = await ChangePassword(client, "Wrong1!", NewPassword);

        // Then
        await ShouldBeWrongCurrentPassword(response);
        using var oldLogin = await client.LogIn(login);
        oldLogin.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task InvalidForm_ChangingPassword_ReturnsEveryFieldError()
    {
        // Given
        using var client = await api.CreateCsrfClient();
        await api.RegisterNewUser(client);

        // When
        using var response = await ChangePassword(client, string.Empty, "Secret11");

        // Then
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.ReadFieldErrors()).ShouldBe(
            ["currentPassword:Identity.Password.Required", "newPassword:Identity.Password.NoSpecialCharacter"],
            ignoreOrder: true);
    }

    [Fact]
    public async Task FiveWrongCurrentPasswords_UsingCorrectPassword_LocksPasswordChangeAndLogin()
    {
        // Given
        using var client = await api.CreateCsrfClient();
        var login = await api.RegisterNewUser(client);
        await FailToChangePassword(client, attempts: 5);

        // When
        using var change = await ChangePassword(client, IdentityApi.Password, NewPassword);
        using var other = await api.CreateCsrfClient();
        using var otherLogin = await other.LogIn(login);

        // Then
        await ShouldBeWrongCurrentPassword(change);
        otherLogin.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await client.StatusOfMe()).ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task ChangedPasswordBetweenFailures_ChangingPassword_CountsAttemptsAgain()
    {
        // Given
        using var client = await api.CreateCsrfClient();
        await api.RegisterNewUser(client);
        await FailToChangePassword(client, attempts: 4);
        using var success = await ChangePassword(client, IdentityApi.Password, NewPassword);
        success.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        await FailToChangePassword(client, attempts: 4);

        // When
        using var response = await ChangePassword(client, NewPassword, IdentityApi.Password);

        // Then
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task NoSession_ChangingProfile_ReturnsUnauthorized()
    {
        // Given
        using var client = await api.CreateCsrfClient();

        // When
        using var update = await client.PutAsJsonAsync(IdentityApi.Me, new { nickname = "Ёж" }, Cancellation);
        using var change = await ChangePassword(client, IdentityApi.Password, NewPassword);

        // Then
        update.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        change.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    static Task<HttpResponseMessage> ChangePassword(HttpClient client, string currentPassword, string newPassword) =>
        client.PostAsJsonAsync(IdentityApi.ChangePassword, new { currentPassword, newPassword }, Cancellation);

    static async Task FailToChangePassword(HttpClient client, int attempts)
    {
        for (var attempt = 0; attempt < attempts; attempt++)
        {
            using var response = await ChangePassword(client, "Wrong1!", NewPassword);
            await ShouldBeWrongCurrentPassword(response);
        }
    }

    static async Task ShouldBeWrongCurrentPassword(HttpResponseMessage response)
    {
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.ReadFieldErrors()).ShouldBe(["currentPassword:Identity.Password.CurrentInvalid"]);
    }
}
