using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace VyatStat.FunctionalTests.Identity;

// A user between the registration and the page that asks for the nickname, through the real host.
public sealed class MissingNicknameTests(DevelopmentApiFactory api) : IClassFixture<DevelopmentApiFactory>
{
    static readonly Uri _events = new("/api/events", UriKind.Relative);
    static readonly Uri _users = new("/api/users", UriKind.Relative);

    static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task NewUser_RequestingCurrentUser_NicknameIsNull()
    {
        // Given
        using var client = await api.CreateCsrfClient();
        await api.RegisterWithoutNickname(client);

        // When
        var me = await ReadMe(client);

        // Then
        me.GetProperty("nickname").ValueKind.ShouldBe(JsonValueKind.Null);
    }

    [Fact]
    public async Task NoNickname_UsingSite_ReturnsNicknameNotGiven()
    {
        // Given
        using var client = await api.CreateCsrfClient();
        await api.RegisterWithoutNickname(client);

        // When
        using var events = await client.GetAsync(_events, Cancellation);
        using var newEvent = await client.PostAsJsonAsync(_events, NewEvent(), Cancellation);
        using var users = await client.GetAsync(_users, Cancellation);

        // Then
        foreach (var response in new[] { events, newEvent, users })
        {
            response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
            (await response.ReadErrorCode()).ShouldBe("Identity.Nickname.NotGiven");
        }
    }

    [Fact]
    public async Task NoSession_RequestingEvents_ReturnsUnauthorized()
    {
        // Given
        using var client = api.CreateBrowserClient();

        // When
        using var response = await client.GetAsync(_events, Cancellation);

        // Then
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task NoNickname_GivingIt_OpensSiteInEverySession()
    {
        // Given
        using var client = await api.CreateCsrfClient();
        var login = await api.RegisterWithoutNickname(client);
        using var other = await api.CreateCsrfClient();
        using var otherLogin = await other.LogIn(login);

        // When
        using var response = await client.PutAsJsonAsync(IdentityApi.Me, new { nickname = "Лиса" }, Cancellation);

        // Then
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        foreach (var session in new[] { client, other })
        {
            using var events = await session.GetAsync(_events, Cancellation);
            events.StatusCode.ShouldBe(HttpStatusCode.OK);
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task GivenNickname_RemovingIt_ReturnsErrorAndKeepsNickname(string? nickname)
    {
        // Given
        using var client = await api.CreateCsrfClient();
        await api.RegisterNewUser(client);

        // When
        using var response = await client.PutAsJsonAsync(IdentityApi.Me, new { nickname }, Cancellation);

        // Then
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ReadMe(client)).GetProperty("nickname").GetString().ShouldBe("Тестер");
    }

    [Fact]
    public async Task UserWithoutNickname_SearchingAndAddingToEvent_IsNotFound()
    {
        // Given
        using var nameless = await api.CreateCsrfClient();
        await api.RegisterWithoutNickname(nameless);
        var namelessId = (await ReadMe(nameless)).GetProperty("id").GetGuid();
        using var client = await api.CreateCsrfClient();
        await api.RegisterNewUser(client);
        using var created = await client.PostAsJsonAsync(_events, NewEvent(), Cancellation);
        created.StatusCode.ShouldBe(HttpStatusCode.Created);
        var eventId = (await created.ReadJson()).GetProperty("id").GetGuid();

        // When
        using var users = await client.GetAsync(new Uri("/api/users?pageSize=100", UriKind.Relative), Cancellation);
        using var added = await client.PostAsJsonAsync(
            new Uri($"/api/events/{eventId}/members", UriKind.Relative),
            new { userId = namelessId },
            Cancellation);

        // Then
        (await users.ReadJson()).GetProperty("items").EnumerateArray()
            .Select(user => user.GetProperty("id").GetGuid())
            .ShouldNotContain(namelessId);
        added.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await added.ReadErrorCode()).ShouldBe("Events.Member.UserNotFound");
    }

    static async Task<JsonElement> ReadMe(HttpClient client)
    {
        using var response = await client.GetAsync(IdentityApi.Me, Cancellation);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return await response.ReadJson();
    }

    static object NewEvent() => new
    {
        name = "Поход",
        description = "",
        schedule = new { startsAt = "2100-01-10T18:00", endsAt = "2100-01-10T21:00", timeZoneId = "Europe/Moscow" },
        privacy = "private",
        registrationPolicy = "auto",
    };
}
