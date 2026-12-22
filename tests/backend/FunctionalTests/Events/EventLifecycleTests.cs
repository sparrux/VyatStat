using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using VyatStat.FunctionalTests.Identity;

namespace VyatStat.FunctionalTests.Events;

// Creating, reading, changing, publishing, cancelling and deleting an event through the real host.
public sealed class EventLifecycleTests(DevelopmentApiFactory api) : IClassFixture<DevelopmentApiFactory>
{
    static readonly Uri _events = new("/api/events", UriKind.Relative);

    static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ValidForm_CreatingEvent_ReturnsDraftAtLocation()
    {
        // Given
        using var client = await CreateUserAsync();

        // When
        using var created = await client.PostAsJsonAsync(_events, Form(), Cancellation);

        // Then
        created.StatusCode.ShouldBe(HttpStatusCode.Created);
        var id = (await created.ReadJson()).GetProperty("id").GetGuid();
        created.Headers.Location!.ToString().ShouldBe($"/api/events/{id}");

        var details = await ReadEventAsync(client, created.Headers.Location);
        details.GetProperty("id").GetGuid().ShouldBe(id);
        details.GetProperty("name").GetString().ShouldBe("Поход");
        details.GetProperty("description").GetString().ShouldBe("Взять воду");
        details.GetProperty("status").GetString().ShouldBe("draft");
        details.GetProperty("privacy").GetString().ShouldBe("public");
        details.GetProperty("registrationStatus").GetString().ShouldBe("closed");
        details.GetProperty("registrationPolicy").GetString().ShouldBe("manual");
        var schedule = details.GetProperty("schedule");
        schedule.GetProperty("startsAt").GetString().ShouldBe("2100-01-10T15:00:00Z");
        schedule.GetProperty("endsAt").GetString().ShouldBe("2100-01-10T18:00:00Z");
        schedule.GetProperty("timeZoneId").GetString().ShouldBe("Europe/Moscow");
        details.GetProperty("access").EnumerateObject().ShouldAllBe(right => right.Value.GetBoolean());
    }

    [Fact]
    public async Task InvalidForm_CreatingEvent_ReturnsEveryFieldError()
    {
        // Given
        using var client = await CreateUserAsync();

        // When
        using var response = await client.PostAsJsonAsync(
            _events,
            Form(name: "ab", startsAt: "2100-01-10T18:00", endsAt: "2100-01-10T17:00"),
            Cancellation);

        // Then
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.ReadFieldErrors()).ShouldBe(
            ["name:Events.Name.TooShort", "schedule.endsAt:Events.Schedule.EndsBeforeStart"],
            ignoreOrder: true);
    }

    // Without the check the event would silently become public.
    [Fact]
    public async Task FormWithoutPrivacy_CreatingEvent_ReturnsBadRequest()
    {
        // Given
        using var client = await CreateUserAsync();
        var form = new
        {
            name = "Поход",
            schedule = new { startsAt = "2100-01-10T18:00", endsAt = "2100-01-10T21:00", timeZoneId = "UTC" },
            registrationPolicy = "manual",
        };

        // When
        using var response = await client.PostAsJsonAsync(_events, form, Cancellation);

        // Then
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.ReadErrorCode()).ShouldBe("Common.BadRequest");
    }

    [Fact]
    public async Task Draft_ReadingAsStranger_ReturnsNotFoundUntilPublished()
    {
        // Given
        using var creator = await CreateUserAsync();
        using var stranger = await CreateUserAsync();
        var item = await CreateEventAsync(creator);
        await ShouldFailAsync(await stranger.GetAsync(item, Cancellation), HttpStatusCode.NotFound, "Events.Event.NotFound");

        // When
        await ShouldSucceedAsync(creator.PostAsync(Action(item, "publish"), null, Cancellation));

        // Then
        var details = await ReadEventAsync(stranger, item);
        details.GetProperty("status").GetString().ShouldBe("published");
        details.GetProperty("access").EnumerateObject().ShouldAllBe(right => !right.Value.GetBoolean());
    }

    [Fact]
    public async Task PublishedPrivateEvent_ReadingAsStranger_ReturnsNotFound()
    {
        // Given
        using var creator = await CreateUserAsync();
        using var stranger = await CreateUserAsync();
        var item = await CreateEventAsync(creator, Form(privacy: "private"));
        await ShouldSucceedAsync(creator.PostAsync(Action(item, "publish"), null, Cancellation));

        // When
        var response = await stranger.GetAsync(item, Cancellation);

        // Then
        await ShouldFailAsync(response, HttpStatusCode.NotFound, "Events.Event.NotFound");
    }

    [Fact]
    public async Task PublishedEvent_ChangingAsStranger_ReturnsForbidden()
    {
        // Given
        using var creator = await CreateUserAsync();
        using var stranger = await CreateUserAsync();
        var item = await CreateEventAsync(creator);
        await ShouldSucceedAsync(creator.PostAsync(Action(item, "publish"), null, Cancellation));

        // When, Then
        await ShouldFailAsync(
            await stranger.PutAsJsonAsync(item, Form(), Cancellation), HttpStatusCode.Forbidden, "Events.Event.Forbidden");
        await ShouldFailAsync(
            await stranger.PostAsync(Action(item, "cancel"), null, Cancellation),
            HttpStatusCode.Forbidden,
            "Events.Event.Forbidden");
        await ShouldFailAsync(
            await stranger.DeleteAsync(item, Cancellation), HttpStatusCode.Forbidden, "Events.Event.Forbidden");
    }

    [Fact]
    public async Task Draft_Updating_ReturnsNewInformation()
    {
        // Given
        using var client = await CreateUserAsync();
        var item = await CreateEventAsync(client);

        // When
        await ShouldSucceedAsync(client.PutAsJsonAsync(
            item, Form(name: "Забег", description: null, privacy: "private"), Cancellation));

        // Then
        var details = await ReadEventAsync(client, item);
        details.GetProperty("name").GetString().ShouldBe("Забег");
        details.GetProperty("description").GetString().ShouldBeEmpty();
        details.GetProperty("privacy").GetString().ShouldBe("private");
    }

    [Fact]
    public async Task DraftStartingInPast_Publishing_ReturnsConflict()
    {
        // Given
        using var client = await CreateUserAsync();
        var item = await CreateEventAsync(client, Form(startsAt: "2020-01-10T18:00", endsAt: "2020-01-10T21:00"));

        // When
        var response = await client.PostAsync(Action(item, "publish"), null, Cancellation);

        // Then
        await ShouldFailAsync(response, HttpStatusCode.Conflict, "Events.Event.StartsInPast");
    }

    [Fact]
    public async Task PublishedEvent_Cancelling_BecomesCancelledAndReadOnly()
    {
        // Given
        using var client = await CreateUserAsync();
        var item = await CreateEventAsync(client);
        await ShouldSucceedAsync(client.PostAsync(Action(item, "publish"), null, Cancellation));

        // When
        await ShouldSucceedAsync(client.PostAsync(Action(item, "cancel"), null, Cancellation));

        // Then
        (await ReadEventAsync(client, item)).GetProperty("status").GetString().ShouldBe("cancelled");
        await ShouldFailAsync(
            await client.PutAsJsonAsync(item, Form(), Cancellation), HttpStatusCode.Conflict, "Events.Event.ReadOnly");
    }

    [Fact]
    public async Task Event_Deleting_IsNotFoundAfterwards()
    {
        // Given
        using var client = await CreateUserAsync();
        var item = await CreateEventAsync(client);

        // When
        await ShouldSucceedAsync(client.DeleteAsync(item, Cancellation));

        // Then
        await ShouldFailAsync(await client.GetAsync(item, Cancellation), HttpStatusCode.NotFound, "Events.Event.NotFound");
        await ShouldFailAsync(await client.DeleteAsync(item, Cancellation), HttpStatusCode.NotFound, "Events.Event.NotFound");
    }

    [Fact]
    public async Task NoSession_CreatingEvent_ReturnsUnauthorized()
    {
        // Given
        using var client = await api.CreateCsrfClient();

        // When
        var response = await client.PostAsJsonAsync(_events, Form(), Cancellation);

        // Then
        await ShouldFailAsync(response, HttpStatusCode.Unauthorized, "Common.Unauthorized");
    }

    // 18:00 in Moscow is 15:00 UTC.
    static object Form(
        string name = "Поход",
        string? description = "Взять воду",
        string startsAt = "2100-01-10T18:00",
        string endsAt = "2100-01-10T21:00",
        string privacy = "public") => new
        {
            name,
            description,
            schedule = new { startsAt, endsAt, timeZoneId = "Europe/Moscow" },
            privacy,
            registrationPolicy = "manual",
        };

    static Uri Action(Uri item, string action) => new($"{item}/{action}", UriKind.Relative);

    async Task<HttpClient> CreateUserAsync()
    {
        var client = await api.CreateCsrfClient();
        await api.RegisterNewUser(client);
        return client;
    }

    static async Task<Uri> CreateEventAsync(HttpClient client, object? form = null)
    {
        using var response = await client.PostAsJsonAsync(_events, form ?? Form(), Cancellation);
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        return response.Headers.Location!;
    }

    static async Task<JsonElement> ReadEventAsync(HttpClient client, Uri item)
    {
        using var response = await client.GetAsync(item, Cancellation);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return await response.ReadJson();
    }

    static async Task ShouldSucceedAsync(Task<HttpResponseMessage> request)
    {
        using var response = await request;
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    static async Task ShouldFailAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        using (response)
        {
            response.StatusCode.ShouldBe(status);
            (await response.ReadErrorCode()).ShouldBe(code);
        }
    }
}
