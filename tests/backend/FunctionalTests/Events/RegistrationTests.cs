using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using VyatStat.FunctionalTests.Identity;

namespace VyatStat.FunctionalTests.Events;

// Opening the registration, applying for an event and deciding on the applications through the real host.
public sealed class RegistrationTests(DevelopmentApiFactory api) : IClassFixture<DevelopmentApiFactory>
{
    static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ManualPolicy_ApplyingAndApproving_ApplicantBecomesMember()
    {
        // Given
        using var organizer = await CreateUserAsync();
        using var applicant = await CreateUserAsync();
        var item = await CreateOpenEventAsync(organizer);

        // When, Then
        var registration = await ApplyAsync(applicant, item);
        var pending = await ReadAsync(applicant, item);
        pending.GetProperty("access").GetProperty("isMember").GetBoolean().ShouldBeFalse();
        var own = pending.GetProperty("ownRegistration");
        own.GetProperty("status").GetString().ShouldBe("pending");
        own.GetProperty("resolvedAt").ValueKind.ShouldBe(JsonValueKind.Null);
        registration.ShouldEndWith(own.GetProperty("id").GetString()!);

        await PostAsync(organizer, $"{registration}/approve");
        var approved = await ReadAsync(applicant, item);
        approved.GetProperty("access").GetProperty("isMember").GetBoolean().ShouldBeTrue();
        approved.GetProperty("ownRegistration").GetProperty("status").GetString().ShouldBe("approved");
        await ShouldFailAsync(
            applicant, $"{item}/registrations", HttpStatusCode.Conflict, "Events.Registration.AlreadyMember");
    }

    [Fact]
    public async Task AutoPolicy_Applying_ApplicantBecomesMemberAtOnce()
    {
        // Given
        using var organizer = await CreateUserAsync();
        using var applicant = await CreateUserAsync();
        var item = await CreateOpenEventAsync(organizer, policy: "auto");

        // When
        await ApplyAsync(applicant, item);

        // Then
        var details = await ReadAsync(applicant, item);
        details.GetProperty("access").GetProperty("isMember").GetBoolean().ShouldBeTrue();
        details.GetProperty("ownRegistration").GetProperty("status").GetString().ShouldBe("approved");
    }

    [Fact]
    public async Task SeveralApplications_Listing_OldestFirstWithNicknamesFilterAndPages()
    {
        // Given
        using var organizer = await CreateUserAsync();
        using var first = await CreateUserAsync("Первый");
        using var second = await CreateUserAsync("Второй");
        var item = await CreateOpenEventAsync(organizer);
        var rejected = await ApplyAsync(first, item);
        await PostAsync(organizer, $"{rejected}/reject");
        await ApplyAsync(second, item);

        // When
        var all = await ReadAsync(organizer, $"{item}/registrations");
        var pending = await ReadAsync(organizer, $"{item}/registrations?isResolved=false");
        var secondPage = await ReadAsync(organizer, $"{item}/registrations?page=2&pageSize=1");

        // Then
        all.GetProperty("totalCount").GetInt32().ShouldBe(2);
        Summaries(all).ShouldBe(["Первый rejected byOrganizer", "Второй pending "]);
        Summaries(pending).ShouldBe(["Второй pending "]);
        Summaries(secondPage).ShouldBe(["Второй pending "]);
    }

    [Fact]
    public async Task ResolvedApplications_ListingHistory_LastResolvedFirstWithoutPending()
    {
        // Given
        using var organizer = await CreateUserAsync();
        using var approved = await CreateUserAsync("Принятый");
        using var rejected = await CreateUserAsync("Отклонённый");
        using var cancelled = await CreateUserAsync("Передумавший");
        using var pending = await CreateUserAsync("Ожидающий");
        var item = await CreateOpenEventAsync(organizer);
        var first = await ApplyAsync(approved, item);
        var second = await ApplyAsync(rejected, item);
        var third = await ApplyAsync(cancelled, item);
        await ApplyAsync(pending, item);

        // When: not in the order of applying
        await PostAsync(cancelled, $"{third}/cancel");
        await PostAsync(organizer, $"{first}/approve");
        await PostAsync(organizer, $"{second}/reject");
        var history = await ReadAsync(organizer, $"{item}/registrations?isResolved=true");

        // Then
        history.GetProperty("totalCount").GetInt32().ShouldBe(3);
        Summaries(history).ShouldBe(
            ["Отклонённый rejected byOrganizer", "Принятый approved ", "Передумавший cancelled "]);
    }

    [Fact]
    public async Task UnknownFilterOrPage_Listing_ReturnsBadRequest()
    {
        // Given
        using var organizer = await CreateUserAsync();
        var item = await CreateOpenEventAsync(organizer);

        // When
        using var filter = await organizer.GetAsync(Relative($"{item}/registrations?isResolved=lost"), Cancellation);
        using var page = await organizer.GetAsync(Relative($"{item}/registrations?page=0"), Cancellation);

        // Then
        filter.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await filter.ReadErrorCode()).ShouldBe("Common.BadRequest");
        page.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await page.ReadFieldErrors()).ShouldBe(["page:Common.Paging.PageOutOfRange"]);
    }

    [Fact]
    public async Task ApplicantOrStranger_ListingApplications_IsRefused()
    {
        // Given
        using var organizer = await CreateUserAsync();
        using var applicant = await CreateUserAsync();
        using var stranger = await CreateUserAsync();
        var item = await CreateOpenEventAsync(organizer);
        await ApplyAsync(applicant, item);

        // When, Then
        await ShouldBeRefusedAsync(applicant, HttpStatusCode.Forbidden, "Events.Event.Forbidden");
        await SetPrivacyAsync(organizer, item, "private");
        await ShouldBeRefusedAsync(applicant, HttpStatusCode.Forbidden, "Events.Event.Forbidden");
        await ShouldBeRefusedAsync(stranger, HttpStatusCode.NotFound, "Events.Event.NotFound");

        async Task ShouldBeRefusedAsync(HttpClient client, HttpStatusCode status, string code)
        {
            using var response = await client.GetAsync(Relative($"{item}/registrations"), Cancellation);
            response.StatusCode.ShouldBe(status);
            (await response.ReadErrorCode()).ShouldBe(code);
        }
    }

    [Fact]
    public async Task PendingApplicationForEventMadePrivate_Cancelling_EventIsHiddenAfterwards()
    {
        // Given
        using var organizer = await CreateUserAsync();
        using var applicant = await CreateUserAsync();
        var item = await CreateOpenEventAsync(organizer);
        var registration = await ApplyAsync(applicant, item);
        await SetPrivacyAsync(organizer, item, "private");
        (await ReadAsync(applicant, item)).GetProperty("privacy").GetString().ShouldBe("private");

        // When
        await PostAsync(applicant, $"{registration}/cancel");

        // Then
        using var response = await applicant.GetAsync(Relative(item), Cancellation);
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task CancelledApplication_ApplyingAgain_LatestIsReturned()
    {
        // Given
        using var organizer = await CreateUserAsync();
        using var applicant = await CreateUserAsync();
        var item = await CreateOpenEventAsync(organizer);
        var first = await ApplyAsync(applicant, item);
        await ShouldFailAsync(
            applicant, $"{item}/registrations", HttpStatusCode.Conflict, "Events.Registration.AlreadyPending");
        await PostAsync(applicant, $"{first}/cancel");

        // When
        var second = await ApplyAsync(applicant, item);

        // Then
        var own = (await ReadAsync(applicant, item)).GetProperty("ownRegistration");
        own.GetProperty("status").GetString().ShouldBe("pending");
        second.ShouldEndWith(own.GetProperty("id").GetString()!);
    }

    [Fact]
    public async Task ClosedRegistration_Applying_ReturnsConflict()
    {
        // Given
        using var organizer = await CreateUserAsync();
        using var applicant = await CreateUserAsync();
        var item = await CreateOpenEventAsync(organizer);

        // When
        await PostAsync(organizer, $"{item}/registration/close");

        // Then
        (await ReadAsync(applicant, item)).GetProperty("registrationStatus").GetString().ShouldBe("closed");
        await ShouldFailAsync(
            applicant, $"{item}/registrations", HttpStatusCode.Conflict, "Events.Registration.Closed");
    }

    static Uri Relative(string path) => new(path, UriKind.Relative);

    static List<string> Summaries(JsonElement page) =>
        [.. page.GetProperty("items").EnumerateArray().Select(row =>
            $"{row.GetProperty("nickname").GetString()} {row.GetProperty("status").GetString()} "
            + row.GetProperty("rejectionReason").GetString())];

    static object Form(string policy = "manual", string privacy = "public") => new
    {
        name = "Поход",
        description = "",
        schedule = new { startsAt = "2100-01-10T18:00", endsAt = "2100-01-10T21:00", timeZoneId = "Europe/Moscow" },
        privacy,
        registrationPolicy = policy,
    };

    async Task<HttpClient> CreateUserAsync(string? nickname = null)
    {
        var client = await api.CreateCsrfClient();
        await api.RegisterNewUser(client);
        if (nickname is not null)
        {
            using var response = await client.PutAsJsonAsync(IdentityApi.Me, new { nickname }, Cancellation);
            response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        }

        return client;
    }

    static async Task<string> CreateOpenEventAsync(HttpClient organizer, string policy = "manual")
    {
        using var response = await organizer.PostAsJsonAsync(Relative("/api/events"), Form(policy), Cancellation);
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var item = response.Headers.Location!.ToString();
        await PostAsync(organizer, $"{item}/publish");
        await PostAsync(organizer, $"{item}/registration/open");
        return item;
    }

    static async Task SetPrivacyAsync(HttpClient organizer, string item, string privacy)
    {
        using var response = await organizer.PutAsJsonAsync(Relative(item), Form(privacy: privacy), Cancellation);
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    // Returns the path of the new application.
    static async Task<string> ApplyAsync(HttpClient applicant, string item)
    {
        using var response = await applicant.PostAsync(Relative($"{item}/registrations"), null, Cancellation);
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        return response.Headers.Location!.ToString();
    }

    static async Task PostAsync(HttpClient client, string path)
    {
        using var response = await client.PostAsync(Relative(path), null, Cancellation);
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    static async Task ShouldFailAsync(HttpClient client, string path, HttpStatusCode status, string code)
    {
        using var response = await client.PostAsync(Relative(path), null, Cancellation);
        response.StatusCode.ShouldBe(status);
        (await response.ReadErrorCode()).ShouldBe(code);
    }

    static async Task<JsonElement> ReadAsync(HttpClient client, string path)
    {
        using var response = await client.GetAsync(Relative(path), Cancellation);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return await response.ReadJson();
    }
}
