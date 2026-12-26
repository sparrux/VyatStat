using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using VyatStat.FunctionalTests.Identity;

namespace VyatStat.FunctionalTests.Events;

// The event lists through the real host. The tests share its database, so each one finds its own events by a unique
// word in the names.
public sealed class EventListTests(DevelopmentApiFactory api) : IClassFixture<DevelopmentApiFactory>
{
    readonly string _word = Guid.CreateVersion7().ToString("N");

    static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task EventsOfEveryKind_ListingAll_VisibleOnesWithoutDrafts()
    {
        // Given
        using var organizer = await CreateUserAsync();
        using var stranger = await CreateUserAsync();
        await CreateEventAsync(organizer, "draft");
        await CreatePublishedAsync(organizer, "private", privacy: "private");
        await CreatePublishedAsync(organizer, "public");
        await PostAsync(organizer, $"{await CreatePublishedAsync(organizer, "cancelled")}/cancel");
        var deleted = await CreatePublishedAsync(organizer, "deleted");
        using (var response = await organizer.DeleteAsync(Relative(deleted), Cancellation))
        {
            response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        }

        // When, Then
        (await ListNamesAsync(stranger)).ShouldBe(["public", "cancelled"], ignoreOrder: true);
        (await ListNamesAsync(organizer)).ShouldBe(["private", "public", "cancelled"], ignoreOrder: true);
    }

    [Fact]
    public async Task MemberAndApplicant_ListingOwnEvents_EachListHasItsEvents()
    {
        // Given
        using var organizer = await CreateUserAsync();
        using var user = await CreateUserAsync();
        await CreateEventAsync(user, "own draft");
        await CreatePublishedAsync(organizer, "other");
        var item = await CreatePublishedAsync(organizer, "applied");
        await PostAsync(organizer, $"{item}/registration/open");
        var registration = await ApplyAsync(user, item);

        // When, Then
        (await ListNamesAsync(user, "&involvement=member")).ShouldBe(["own draft"]);
        (await ListNamesAsync(user, "&involvement=applied")).ShouldBe(["applied"]);
        (await ListNamesAsync(organizer, "&involvement=applied")).ShouldBeEmpty();

        await PostAsync(organizer, $"{registration}/approve");
        (await ListNamesAsync(user, "&involvement=member")).ShouldBe(["own draft", "applied"], ignoreOrder: true);
        (await ListNamesAsync(user, "&involvement=applied")).ShouldBeEmpty();
    }

    [Fact]
    public async Task RejectedApplication_ListingApplied_EventIsNotListed()
    {
        // Given
        using var organizer = await CreateUserAsync();
        using var user = await CreateUserAsync();
        var item = await CreatePublishedAsync(organizer, "applied");
        await PostAsync(organizer, $"{item}/registration/open");
        await PostAsync(organizer, $"{await ApplyAsync(user, item)}/reject");

        // When, Then
        (await ListNamesAsync(user, "&involvement=applied")).ShouldBeEmpty();
    }

    [Theory]
    [InlineData("поход", "Зимний ПОХОД")]
    [InlineData("100%", "Готовность 100%")]
    [InlineData("нет такого", null)]
    public async Task PartOfName_Searching_FindsItInAnyCaseAndLiterally(string search, string? expected)
    {
        // Given
        using var organizer = await CreateUserAsync();
        await CreateEventAsync(organizer, "Зимний ПОХОД");
        await CreateEventAsync(organizer, "Готовность 100%");
        await CreateEventAsync(organizer, "Готовность 1000");

        // When: the drafts of a new user are only their own, so the unique word is not needed.
        var found = await ReadAsync(
            organizer, $"/api/events?involvement=member&search={Uri.EscapeDataString(search)}");

        // Then
        NamesOf(found).ShouldBe(expected is null ? [] : [expected]);
    }

    [Theory]
    [InlineData("", "late,middle,early")]
    [InlineData("&sortOrder=asc", "early,middle,late")]
    [InlineData("&sortBy=startsAt&sortOrder=desc", "late,middle,early")]
    [InlineData("&sortBy=createdAt", "early,late,middle")]
    [InlineData("&sortBy=createdAt&sortOrder=asc", "middle,late,early")]
    public async Task SeveralEvents_Sorting_OrderedByDate(string sorting, string expected)
    {
        // Given
        using var organizer = await CreateUserAsync();
        await CreatePublishedAsync(organizer, "middle", day: 11);
        await CreatePublishedAsync(organizer, "late", day: 12);
        await CreatePublishedAsync(organizer, "early", day: 10);

        // When, Then
        (await ListNamesAsync(organizer, sorting)).ShouldBe(expected.Split(','));
    }

    // The event is on 10 January 2100 from 15:00 to 18:00 UTC.
    [Theory]
    [InlineData("2100-01-10T16:00:00Z", "2100-01-10T17:00:00Z", true)]
    [InlineData("2100-01-10T17:59:59Z", null, true)]
    [InlineData("2100-01-10T18:00:00Z", null, false)]
    [InlineData(null, "2100-01-10T15:00:01Z", true)]
    [InlineData(null, "2100-01-10T15:00:00Z", false)]
    [InlineData("2100-01-10T20:59:59+03:00", null, true)]
    [InlineData("2100-01-10T21:00:00+03:00", null, false)]
    public async Task Period_Listing_FindsOverlappingEvents(string? from, string? to, bool isFound)
    {
        // Given
        using var organizer = await CreateUserAsync();
        await CreatePublishedAsync(organizer, "event");
        var period = (from is null ? "" : $"&from={Uri.EscapeDataString(from)}")
            + (to is null ? "" : $"&to={Uri.EscapeDataString(to)}");

        // When, Then
        (await ListNamesAsync(organizer, period)).ShouldBe(isFound ? ["event"] : []);
    }

    // Equal dates: without the id as the last key an event could be on both pages or on none.
    [Fact]
    public async Task EventsWithSameStart_ReadingPages_EachEventIsOnOnePage()
    {
        // Given
        using var organizer = await CreateUserAsync();
        foreach (var name in new[] { "first", "second", "third" })
        {
            await CreatePublishedAsync(organizer, name);
        }

        // When
        var page = await ReadAsync(organizer, $"/api/events?search={_word}&pageSize=2");
        var next = await ReadAsync(organizer, $"/api/events?search={_word}&pageSize=2&page=2");

        // Then
        page.GetProperty("totalCount").GetInt32().ShouldBe(3);
        NamesOf(page).ShouldBe(["third", "second"]);
        NamesOf(next).ShouldBe(["first"]);
    }

    [Fact]
    public async Task PublishedEvent_Listing_ReturnsItsSummary()
    {
        // Given
        using var organizer = await CreateUserAsync();
        var item = await CreatePublishedAsync(organizer, "event");

        // When
        var list = await ReadAsync(organizer, $"/api/events?search={_word}");

        // Then
        var summary = list.GetProperty("items").EnumerateArray().ShouldHaveSingleItem();
        item.ShouldEndWith(summary.GetProperty("id").GetString()!);
        summary.GetProperty("status").GetString().ShouldBe("published");
        summary.GetProperty("privacy").GetString().ShouldBe("public");
        summary.GetProperty("registrationStatus").GetString().ShouldBe("closed");
        var schedule = summary.GetProperty("schedule");
        schedule.GetProperty("startsAt").GetString().ShouldBe("2100-01-10T15:00:00Z");
        schedule.GetProperty("endsAt").GetString().ShouldBe("2100-01-10T18:00:00Z");
        schedule.GetProperty("timeZoneId").GetString().ShouldBe("Europe/Moscow");
    }

    [Fact]
    public async Task EventWithMembers_Listing_ReturnsOwnParticipationAndMemberCount()
    {
        // Given
        using var organizer = await CreateUserAsync();
        using var member = await CreateUserAsync();
        using var former = await CreateUserAsync();
        using var applicant = await CreateUserAsync();
        var item = await CreatePublishedAsync(organizer, "event");
        await PostAsync(organizer, $"{item}/registration/open");
        await PostAsync(organizer, $"{await ApplyAsync(member, item)}/approve");
        await PostAsync(organizer, $"{await ApplyAsync(former, item)}/approve");
        await PostAsync(former, $"{item}/leave");
        await ApplyAsync(applicant, item);

        // When, Then
        await ShouldSeeAsync(organizer, isMember: true);
        await ShouldSeeAsync(member, isMember: true);
        await ShouldSeeAsync(former, isMember: false);
        await ShouldSeeAsync(applicant, isMember: false);

        async Task ShouldSeeAsync(HttpClient client, bool isMember)
        {
            var list = await ReadAsync(client, $"/api/events?search={_word}");
            var summary = list.GetProperty("items").EnumerateArray().ShouldHaveSingleItem();
            summary.GetProperty("isMember").GetBoolean().ShouldBe(isMember);
            summary.GetProperty("memberCount").GetInt32().ShouldBe(2);
        }
    }

    [Fact]
    public async Task InvalidPageAndPeriod_Listing_ReturnsEveryFieldError()
    {
        // Given
        using var user = await CreateUserAsync();

        // When
        using var response = await user.GetAsync(
            Relative("/api/events?page=0&from=2100-01-02T00:00:00Z&to=2100-01-01T00:00:00Z"), Cancellation);

        // Then
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.ReadFieldErrors()).ShouldBe(
            ["page:Common.Paging.PageOutOfRange", "to:Events.Period.EndsBeforeStart"], ignoreOrder: true);
    }

    [Theory]
    [InlineData("sortBy=name")]
    [InlineData("sortOrder=descending")]
    [InlineData("involvement=creator")]
    [InlineData("from=yesterday")]
    public async Task UnknownValue_Listing_ReturnsBadRequest(string parameter)
    {
        // Given
        using var user = await CreateUserAsync();

        // When
        using var response = await user.GetAsync(Relative($"/api/events?{parameter}"), Cancellation);

        // Then
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.ReadErrorCode()).ShouldBe("Common.BadRequest");
    }

    [Fact]
    public async Task NoSession_Listing_ReturnsUnauthorized()
    {
        // Given
        using var client = await api.CreateCsrfClient();

        // When
        using var response = await client.GetAsync(Relative("/api/events"), Cancellation);

        // Then
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    static Uri Relative(string path) => new(path, UriKind.Relative);

    async Task<HttpClient> CreateUserAsync()
    {
        var client = await api.CreateCsrfClient();
        await api.RegisterNewUser(client);

        return client;
    }

    async Task<string[]> ListNamesAsync(HttpClient client, string parameters = "") =>
        NamesOf(await ReadAsync(client, $"/api/events?search={_word}{parameters}"));

    // Without the unique word.
    string[] NamesOf(JsonElement list) =>
        [.. list.GetProperty("items").EnumerateArray()
            .Select(item => item.GetProperty("name").GetString()!.Replace($" {_word}", "", StringComparison.Ordinal))];

    async Task<string> CreatePublishedAsync(
        HttpClient organizer,
        string name,
        string privacy = "public",
        int day = 10)
    {
        var item = await CreateEventAsync(organizer, name, privacy, day);
        await PostAsync(organizer, $"{item}/publish");

        return item;
    }

    async Task<string> CreateEventAsync(
        HttpClient organizer,
        string name,
        string privacy = "public",
        int day = 10)
    {
        var form = new
        {
            name = $"{name} {_word}",
            description = "",
            schedule = new
            {
                startsAt = $"2100-01-{day}T18:00",
                endsAt = $"2100-01-{day}T21:00",
                timeZoneId = "Europe/Moscow",
            },
            privacy,
            registrationPolicy = "manual",
        };
        using var response = await organizer.PostAsJsonAsync(Relative("/api/events"), form, Cancellation);
        response.StatusCode.ShouldBe(HttpStatusCode.Created);

        return response.Headers.Location!.ToString();
    }

    // Returns the path of the application.
    static async Task<string> ApplyAsync(HttpClient client, string item)
    {
        using var response = await client.PostAsync(Relative($"{item}/registrations"), null, Cancellation);
        response.StatusCode.ShouldBe(HttpStatusCode.Created);

        return response.Headers.Location!.ToString();
    }

    static async Task PostAsync(HttpClient client, string path)
    {
        using var response = await client.PostAsync(Relative(path), null, Cancellation);
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    static async Task<JsonElement> ReadAsync(HttpClient client, string path)
    {
        using var response = await client.GetAsync(Relative(path), Cancellation);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        return await response.ReadJson();
    }
}
