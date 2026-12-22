using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using VyatStat.FunctionalTests.Identity;

namespace VyatStat.FunctionalTests.Events;

// Creating, editing, listing, assigning and deleting roles through the real host.
public sealed class RoleTests(DevelopmentApiFactory api) : IClassFixture<DevelopmentApiFactory>
{
    static readonly string[] _flags =
    [
        "canEditInfo", "canPublish", "canCancel", "canChangeRegistrationStatus", "canManageRegistrations",
        "canAddActors", "canRemoveActors", "canAssignRoles", "canManageRoles",
    ];

    static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task CustomRole_CreatingAssigningEditingAndDeleting_AccessOfMemberFollows()
    {
        // Given
        using var creator = await CreateUserAsync();
        using var user = await CreateUserAsync();
        var item = await CreateEventAsync(creator);
        var member = await AddMemberAsync(creator, item, user);

        // When, Then
        var role = await CreateRoleAsync(creator, item, "Повар", "canPublish");
        await ShouldSucceedAsync(creator.PutAsJsonAsync(
            Relative($"{member}/roles"), new { roleIds = new[] { IdOf(role) } }, Cancellation));
        (await AccessOfAsync(user, item)).ShouldBe(["canPublish"]);

        await ShouldSucceedAsync(creator.PutAsJsonAsync(
            Relative(role), Role("Шеф", "canCancel", "canAddActors"), Cancellation));
        (await AccessOfAsync(user, item)).ShouldBe(["canCancel", "canAddActors"]);
        (await RolesOfAsync(creator, item, member)).ShouldBe(["Шеф"]);

        await ShouldSucceedAsync(creator.DeleteAsync(Relative(role), Cancellation));
        (await AccessOfAsync(user, item)).ShouldBeEmpty();
        (await RolesOfAsync(creator, item, member)).ShouldBe(["Participant"]);
        await ShouldFailAsync(
            creator.DeleteAsync(Relative(role), Cancellation), HttpStatusCode.NotFound, "Events.Role.NotFound");
    }

    [Fact]
    public async Task SeveralRoles_Listing_BuiltInFirstWithPermissionsAndPages()
    {
        // Given
        using var creator = await CreateUserAsync();
        using var user = await CreateUserAsync();
        var item = await CreateEventAsync(creator);
        await AddMemberAsync(creator, item, user);
        await CreateRoleAsync(creator, item, "B", "canPublish");
        await CreateRoleAsync(creator, item, "A");

        // When
        var all = await ReadAsync(user, $"{item}/roles");
        var lastPage = await ReadAsync(user, $"{item}/roles?page=2&pageSize=4");

        // Then
        all.GetProperty("totalCount").GetInt32().ShouldBe(5);
        all.GetProperty("items").EnumerateArray()
            .Select(role => $"{role.GetProperty("kind").GetString()} {role.GetProperty("name").GetString()} "
                + string.Join(',', Granted(role.GetProperty("permissions"))))
            .ShouldBe(
            [
                $"creator Creator {string.Join(',', _flags)}",
                $"organizer Organizer {string.Join(',', _flags[..^1])}",
                "participant Participant ",
                "custom A ",
                "custom B canPublish",
            ]);
        lastPage.GetProperty("items").EnumerateArray().ShouldHaveSingleItem()
            .GetProperty("name").GetString().ShouldBe("B");
    }

    [Fact]
    public async Task UserWhoIsNotMember_ListingRoles_ReturnsForbiddenOrNotFound()
    {
        // Given
        using var creator = await CreateUserAsync();
        using var stranger = await CreateUserAsync();
        var hidden = await CreateEventAsync(creator);
        var visible = await CreateEventAsync(creator, privacy: "public");
        await ShouldSucceedAsync(creator.PostAsync(Relative($"{visible}/publish"), null, Cancellation));

        // When, Then
        await ShouldFailAsync(
            stranger.GetAsync(Relative($"{visible}/roles"), Cancellation),
            HttpStatusCode.Forbidden,
            "Events.Event.Forbidden");
        await ShouldFailAsync(
            stranger.GetAsync(Relative($"{hidden}/roles"), Cancellation),
            HttpStatusCode.NotFound,
            "Events.Event.NotFound");
    }

    [Fact]
    public async Task Organizer_GivingThemselvesStrongerRole_ReturnsForbidden()
    {
        // Given
        using var creator = await CreateUserAsync();
        using var organizer = await CreateUserAsync();
        var item = await CreateEventAsync(creator);
        var member = await AddMemberAsync(creator, item, organizer);
        var strong = await CreateRoleAsync(creator, item, "Заместитель", "canManageRoles");
        var organizerRole = (await ReadAsync(creator, $"{item}/roles")).GetProperty("items")[1].GetProperty("id").GetGuid();
        await ShouldSucceedAsync(creator.PutAsJsonAsync(
            Relative($"{member}/roles"), new { roleIds = new[] { organizerRole } }, Cancellation));

        // When, Then
        await ShouldFailAsync(
            organizer.PutAsJsonAsync(
                Relative($"{member}/roles"), new { roleIds = new[] { organizerRole, IdOf(strong) } }, Cancellation),
            HttpStatusCode.Forbidden,
            "Events.Role.BeyondOwnPermissions");
    }

    [Fact]
    public async Task InvalidForms_Sending_ReturnsBadRequest()
    {
        // Given
        using var creator = await CreateUserAsync();
        using var user = await CreateUserAsync();
        var item = await CreateEventAsync(creator);
        var member = await AddMemberAsync(creator, item, user);

        // When, Then
        await ShouldBeInvalidAsync(CreateAsync(Role(" ")), "name:Events.Role.NameRequired");
        await ShouldBeInvalidAsync(CreateAsync(Role(new string('я', 51))), "name:Events.Role.NameTooLong");
        await ShouldBeInvalidAsync(
            creator.PutAsJsonAsync(Relative($"{member}/roles"), new { roleIds = Array.Empty<Guid>() }, Cancellation),
            "roleIds:Events.Member.RolesRequired");

        await ShouldBeInvalidAsync(
            CreateAsync(new { name = "Повар", permissions = (object?)null }),
            "permissions:Events.Role.PermissionsRequired");
        await ShouldBeInvalidAsync(
            creator.PutAsJsonAsync(Relative($"{member}/roles"), new { roleIds = (object?)null }, Cancellation),
            "roleIds:Events.Member.RolesRequired");

        object[] malformed =
        [
            new { name = "Повар" },
            new { name = "Повар", permissions = new { canPublish = true } },
        ];
        foreach (var body in malformed)
        {
            await ShouldFailAsync(CreateAsync(body), HttpStatusCode.BadRequest, "Common.BadRequest");
        }

        Task<HttpResponseMessage> CreateAsync(object body) =>
            creator.PostAsJsonAsync(Relative($"{item}/roles"), body, Cancellation);
    }

    static Uri Relative(string path) => new(path, UriKind.Relative);

    static Guid IdOf(string path) => Guid.Parse(path[(path.LastIndexOf('/') + 1)..]);

    static object Role(string name, params string[] granted) =>
        new { name, permissions = _flags.ToDictionary(flag => flag, flag => granted.Contains(flag)) };

    static List<string> Granted(JsonElement permissions) =>
        [.. _flags.Where(flag => permissions.GetProperty(flag).GetBoolean())];

    static async Task<List<string>> AccessOfAsync(HttpClient client, string item) =>
        Granted((await ReadAsync(client, item)).GetProperty("access"));

    static async Task<List<string?>> RolesOfAsync(HttpClient client, string item, string member) =>
        [.. (await ReadAsync(client, $"{item}/members")).GetProperty("items").EnumerateArray()
            .Single(row => row.GetProperty("id").GetGuid() == IdOf(member))
            .GetProperty("roles").EnumerateArray()
            .Select(role => role.GetProperty("name").GetString())];

    async Task<HttpClient> CreateUserAsync()
    {
        var client = await api.CreateCsrfClient();
        await api.RegisterNewUser(client);
        return client;
    }

    static async Task<string> CreateEventAsync(HttpClient creator, string privacy = "private")
    {
        var form = new
        {
            name = "Поход",
            description = "",
            schedule = new { startsAt = "2100-01-10T18:00", endsAt = "2100-01-10T21:00", timeZoneId = "Europe/Moscow" },
            privacy,
            registrationPolicy = "auto",
        };
        return await CreatedPathAsync(creator.PostAsJsonAsync(Relative("/api/events"), form, Cancellation));
    }

    // Returns the path of the new role.
    static Task<string> CreateRoleAsync(HttpClient creator, string item, string name, params string[] granted) =>
        CreatedPathAsync(creator.PostAsJsonAsync(Relative($"{item}/roles"), Role(name, granted), Cancellation));

    // Returns the path of the new member.
    static async Task<string> AddMemberAsync(HttpClient creator, string item, HttpClient user)
    {
        var userId = (await ReadAsync(user, IdentityApi.Me.ToString())).GetProperty("id").GetGuid();
        return await CreatedPathAsync(
            creator.PostAsJsonAsync(Relative($"{item}/members"), new { userId }, Cancellation));
    }

    static async Task<string> CreatedPathAsync(Task<HttpResponseMessage> request)
    {
        using var response = await request;
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        return response.Headers.Location!.ToString();
    }

    static async Task ShouldSucceedAsync(Task<HttpResponseMessage> request)
    {
        using var response = await request;
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    static async Task ShouldBeInvalidAsync(Task<HttpResponseMessage> request, string error)
    {
        using var response = await request;
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.ReadFieldErrors()).ShouldBe([error]);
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
