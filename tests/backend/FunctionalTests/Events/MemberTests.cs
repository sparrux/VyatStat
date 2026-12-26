using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using VyatStat.FunctionalTests.Identity;

namespace VyatStat.FunctionalTests.Events;

// Adding, listing and removing members and leaving an event through the real host.
public sealed class MemberTests(DevelopmentApiFactory api) : IClassFixture<DevelopmentApiFactory>
{
    static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task PrivateDraft_AddingAndRemovingUser_EventIsVisibleOnlyToMember()
    {
        // Given
        using var organizer = await CreateUserAsync();
        using var user = await CreateUserAsync();
        var item = await CreateEventAsync(organizer);
        await ShouldFailAsync(
            user.GetAsync(Relative(item), Cancellation), HttpStatusCode.NotFound, "Events.Event.NotFound");

        // When, Then
        var member = await AddAsync(organizer, item, await IdOfAsync(user));
        (await ReadAsync(user, item)).GetProperty("access").GetProperty("isMember").GetBoolean().ShouldBeTrue();

        using (var removed = await organizer.DeleteAsync(Relative(member), Cancellation))
        {
            removed.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        }

        await ShouldFailAsync(
            user.GetAsync(Relative(item), Cancellation), HttpStatusCode.NotFound, "Events.Event.NotFound");
        await ShouldFailAsync(
            organizer.DeleteAsync(Relative(member), Cancellation), HttpStatusCode.NotFound, "Events.Member.NotFound");
    }

    [Fact]
    public async Task EqualMembers_Listing_EarliestFirstWithNicknamesRolesAndPages()
    {
        // Given
        using var organizer = await CreateUserAsync("Создатель");
        using var first = await CreateUserAsync("Первый");
        using var second = await CreateUserAsync("Второй");
        var item = await CreateEventAsync(organizer);
        await AddAsync(organizer, item, await IdOfAsync(first));
        var member = await AddAsync(organizer, item, await IdOfAsync(second));

        // When
        var all = await ReadAsync(first, $"{item}/members");
        var lastPage = await ReadAsync(first, $"{item}/members?page=2&pageSize=2");

        // Then
        all.GetProperty("totalCount").GetInt32().ShouldBe(3);
        Summaries(all).ShouldBe(["Создатель creator,organizer", "Первый participant", "Второй participant"]);
        Summaries(lastPage).ShouldBe(["Второй participant"]);
        var row = lastPage.GetProperty("items")[0];
        member.ShouldEndWith(row.GetProperty("id").GetString()!);
        row.GetProperty("userId").GetGuid().ShouldBe(await IdOfAsync(second));
    }

    [Fact]
    public async Task MembersWithDifferentRoles_ListingPages_OrderedByHighestRole()
    {
        // Given
        using var creator = await CreateUserAsync("Создатель");
        using var participant = await CreateUserAsync("Участник");
        using var custom = await CreateUserAsync("Заместитель");
        using var organizer = await CreateUserAsync("Организатор");
        var item = await CreateEventAsync(creator);
        await AddAsync(creator, item, await IdOfAsync(participant));
        var customMember = await AddAsync(creator, item, await IdOfAsync(custom));
        var organizerMember = await AddAsync(creator, item, await IdOfAsync(organizer));
        var roles = (await ReadAsync(creator, $"{item}/roles")).GetProperty("items").EnumerateArray().ToList();
        await AssignAsync(organizerMember, RoleOf("organizer"));
        await AssignAsync(customMember, RoleOf("participant"), await CreateRoleAsync(creator, item));

        // When
        var firstPage = await ReadAsync(creator, $"{item}/members?pageSize=2");
        var lastPage = await ReadAsync(creator, $"{item}/members?pageSize=2&page=2");

        // Then
        Summaries(firstPage).ShouldBe(["Создатель creator,organizer", "Организатор organizer"]);
        Summaries(lastPage).ShouldBe(["Заместитель participant,custom", "Участник participant"]);

        Guid RoleOf(string kind) =>
            roles.Single(role => role.GetProperty("kind").GetString() == kind).GetProperty("id").GetGuid();

        async Task AssignAsync(string member, params Guid[] roleIds)
        {
            using var response = await creator.PutAsJsonAsync(
                Relative($"{member}/roles"), new { roleIds }, Cancellation);
            response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        }
    }

    [Fact]
    public async Task Event_ReadingByOtherUser_ReturnsCurrentNicknameOfCreator()
    {
        // Given
        using var creator = await CreateUserAsync("Создатель");
        using var member = await CreateUserAsync("Участник");
        var item = await CreateEventAsync(creator);
        await AddAsync(creator, item, await IdOfAsync(member));

        // When, Then
        (await ReadAsync(member, item)).GetProperty("creatorNickname").GetString().ShouldBe("Создатель");
        await RenameAsync(creator, "Новое имя");
        (await ReadAsync(member, item)).GetProperty("creatorNickname").GetString().ShouldBe("Новое имя");
    }

    [Fact]
    public async Task MemberFormerMemberAndStranger_SearchingCandidates_OnlyMemberIsMarked()
    {
        // Given
        var word = Guid.CreateVersion7().ToString("N")[^12..];
        using var organizer = await CreateUserAsync();
        using var member = await CreateUserAsync($"А {word}");
        using var former = await CreateUserAsync($"Б {word}");
        using var stranger = await CreateUserAsync($"В {word}");
        var item = await CreateEventAsync(organizer);
        await AddAsync(organizer, item, await IdOfAsync(member));
        await AddAsync(organizer, item, await IdOfAsync(former));
        await PostAsync(former, $"{item}/leave");

        // When
        var found = await ReadAsync(organizer, $"{item}/candidates?search={word.ToUpperInvariant()}");
        var lastPage = await ReadAsync(organizer, $"{item}/candidates?search={word}&page=2&pageSize=2");

        // Then
        found.GetProperty("totalCount").GetInt32().ShouldBe(3);
        Candidates(found).ShouldBe([$"А {word} True", $"Б {word} False", $"В {word} False"]);
        Candidates(lastPage).ShouldBe([$"В {word} False"]);
        lastPage.GetProperty("items")[0].GetProperty("userId").GetGuid().ShouldBe(await IdOfAsync(stranger));

        static List<string> Candidates(JsonElement page) =>
            [.. page.GetProperty("items").EnumerateArray().Select(row =>
                $"{row.GetProperty("nickname").GetString()} {row.GetProperty("isMember").GetBoolean()}")];
    }

    [Fact]
    public async Task ParticipantStrangerOrWrongPage_SearchingCandidates_IsRefused()
    {
        // Given
        using var organizer = await CreateUserAsync();
        using var participant = await CreateUserAsync();
        using var stranger = await CreateUserAsync();
        var item = await CreateEventAsync(organizer);
        await AddAsync(organizer, item, await IdOfAsync(participant));
        var candidates = Relative($"{item}/candidates");

        // When, Then
        await ShouldFailAsync(
            participant.GetAsync(candidates, Cancellation), HttpStatusCode.Forbidden, "Events.Event.Forbidden");
        await ShouldFailAsync(
            stranger.GetAsync(candidates, Cancellation), HttpStatusCode.NotFound, "Events.Event.NotFound");
        await ShouldFailAsync(
            organizer.GetAsync(Relative($"{item}/candidates?pageSize=101"), Cancellation),
            HttpStatusCode.BadRequest,
            "Common.Validation");
    }

    [Fact]
    public async Task Stranger_ListingMembers_SeesThemOnlyIfEventIsVisible()
    {
        // Given
        using var organizer = await CreateUserAsync("Создатель");
        using var stranger = await CreateUserAsync();
        var hidden = await CreateEventAsync(organizer);
        var visible = await CreateEventAsync(organizer, privacy: "public");
        await PostAsync(organizer, $"{visible}/publish");

        // When
        var members = await ReadAsync(stranger, $"{visible}/members");

        // Then
        Summaries(members).ShouldBe(["Создатель creator,organizer"]);
        await ShouldFailAsync(
            stranger.GetAsync(Relative($"{hidden}/members"), Cancellation),
            HttpStatusCode.NotFound,
            "Events.Event.NotFound");
    }

    [Fact]
    public async Task PageOutOfRange_ListingMembers_ReturnsBadRequest()
    {
        // Given
        using var organizer = await CreateUserAsync();
        var item = await CreateEventAsync(organizer);

        // When
        using var response = await organizer.GetAsync(Relative($"{item}/members?page=0"), Cancellation);

        // Then
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.ReadFieldErrors()).ShouldBe(["page:Common.Paging.PageOutOfRange"]);
    }

    [Fact]
    public async Task UnknownMissingOrRepeatedUser_Adding_ReturnsErrorAndNobodyIsAdded()
    {
        // Given
        using var organizer = await CreateUserAsync();
        var item = await CreateEventAsync(organizer);

        // When, Then
        await ShouldFailAsync(
            TryAddAsync(organizer, item, new { userId = Guid.CreateVersion7() }),
            HttpStatusCode.NotFound,
            "Events.Member.UserNotFound");
        await ShouldFailAsync(
            TryAddAsync(organizer, item, new { }), HttpStatusCode.BadRequest, "Common.BadRequest");
        await ShouldFailAsync(
            TryAddAsync(organizer, item, new { userId = await IdOfAsync(organizer) }),
            HttpStatusCode.Conflict,
            "Events.Member.AlreadyMember");
        (await ReadAsync(organizer, $"{item}/members")).GetProperty("totalCount").GetInt32().ShouldBe(1);
    }

    [Fact]
    public async Task Participant_AddingUser_ReturnsForbidden()
    {
        // Given
        using var organizer = await CreateUserAsync();
        using var participant = await CreateUserAsync();
        var item = await CreateEventAsync(organizer);
        await AddAsync(organizer, item, await IdOfAsync(participant));

        // When, Then
        await ShouldFailAsync(
            TryAddAsync(participant, item, new { userId = Guid.CreateVersion7() }),
            HttpStatusCode.Forbidden,
            "Events.Event.Forbidden");
    }

    [Fact]
    public async Task MemberWhoLeft_Applying_BecomesMemberAgain()
    {
        // Given
        using var organizer = await CreateUserAsync();
        using var user = await CreateUserAsync();
        var item = await CreateEventAsync(organizer, privacy: "public");
        await PostAsync(organizer, $"{item}/publish");
        await PostAsync(organizer, $"{item}/registration/open");
        await AddAsync(organizer, item, await IdOfAsync(user));

        // When, Then
        await PostAsync(user, $"{item}/leave");
        (await ReadAsync(user, item)).GetProperty("access").GetProperty("isMember").GetBoolean().ShouldBeFalse();
        (await ReadAsync(user, $"{item}/members")).GetProperty("totalCount").GetInt32().ShouldBe(1);

        using var applied = await user.PostAsync(Relative($"{item}/registrations"), null, Cancellation);
        applied.StatusCode.ShouldBe(HttpStatusCode.Created);
        (await ReadAsync(user, item)).GetProperty("access").GetProperty("isMember").GetBoolean().ShouldBeTrue();
        (await ReadAsync(user, $"{item}/members")).GetProperty("totalCount").GetInt32().ShouldBe(2);
    }

    [Fact]
    public async Task Creator_Leaving_ReturnsConflict()
    {
        // Given
        using var organizer = await CreateUserAsync();
        var item = await CreateEventAsync(organizer);

        // When, Then
        await ShouldFailAsync(
            organizer.PostAsync(Relative($"{item}/leave"), null, Cancellation),
            HttpStatusCode.Conflict,
            "Events.Member.CreatorCannotLeave");
    }

    static Uri Relative(string path) => new(path, UriKind.Relative);

    static List<string> Summaries(JsonElement page) =>
        [.. page.GetProperty("items").EnumerateArray().Select(row =>
            $"{row.GetProperty("nickname").GetString()} {string.Join(',', Kinds(row))}")];

    static IEnumerable<string?> Kinds(JsonElement member) =>
        member.GetProperty("roles").EnumerateArray().Select(role => role.GetProperty("kind").GetString());

    async Task<HttpClient> CreateUserAsync(string? nickname = null)
    {
        var client = await api.CreateCsrfClient();
        await api.RegisterNewUser(client);
        if (nickname is not null)
        {
            await RenameAsync(client, nickname);
        }

        return client;
    }

    static async Task RenameAsync(HttpClient client, string nickname)
    {
        using var response = await client.PutAsJsonAsync(IdentityApi.Me, new { nickname }, Cancellation);
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    static async Task<Guid> IdOfAsync(HttpClient client)
    {
        using var response = await client.GetAsync(IdentityApi.Me, Cancellation);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (await response.ReadJson()).GetProperty("id").GetGuid();
    }

    static async Task<string> CreateEventAsync(HttpClient organizer, string privacy = "private")
    {
        var form = new
        {
            name = "Поход",
            description = "",
            schedule = new { startsAt = "2100-01-10T18:00", endsAt = "2100-01-10T21:00", timeZoneId = "Europe/Moscow" },
            privacy,
            registrationPolicy = "auto",
        };
        using var response = await organizer.PostAsJsonAsync(Relative("/api/events"), form, Cancellation);
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        return response.Headers.Location!.ToString();
    }

    // Returns the id of a role without any rights.
    static async Task<Guid> CreateRoleAsync(HttpClient creator, string item)
    {
        var permissions = new
        {
            canEditInfo = false,
            canPublish = false,
            canCancel = false,
            canChangeRegistrationStatus = false,
            canManageRegistrations = false,
            canAddActors = false,
            canRemoveActors = false,
            canAssignRoles = false,
            canManageRoles = false,
        };
        using var response = await creator.PostAsJsonAsync(
            Relative($"{item}/roles"), new { name = "Заместитель", permissions }, Cancellation);
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        return (await response.ReadJson()).GetProperty("id").GetGuid();
    }

    static Task<HttpResponseMessage> TryAddAsync(HttpClient client, string item, object body) =>
        client.PostAsJsonAsync(Relative($"{item}/members"), body, Cancellation);

    // Returns the path of the new member.
    static async Task<string> AddAsync(HttpClient organizer, string item, Guid userId)
    {
        using var response = await TryAddAsync(organizer, item, new { userId });
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        return response.Headers.Location!.ToString();
    }

    static async Task PostAsync(HttpClient client, string path)
    {
        using var response = await client.PostAsync(Relative(path), null, Cancellation);
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    static async Task ShouldFailAsync(Task<HttpResponseMessage> request, HttpStatusCode status, string code)
    {
        using var response = await request;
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
