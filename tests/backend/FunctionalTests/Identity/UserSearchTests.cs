using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace VyatStat.FunctionalTests.Identity;

// Search by the nickname and the pagination through the real host. The tests share a database, so each one uses its
// own nicknames.
public sealed class UserSearchTests(DevelopmentApiFactory api) : IClassFixture<DevelopmentApiFactory>
{
    static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task PartOfNicknameInOtherLetterCase_Searching_ReturnsMatchesOrderedByNickname()
    {
        // Given
        using var client = await SignInWithNickname("Лесной Ёжик");
        using var second = await SignInWithNickname("Ёжиков");
        using var other = await SignInWithNickname("Барсук");

        // When
        var page = await Search(client, "?search=ЁЖИК");

        // Then
        Nicknames(page).ShouldBe(["Ёжиков", "Лесной Ёжик"]);
        page.GetProperty("page").GetInt32().ShouldBe(1);
        page.GetProperty("pageSize").GetInt32().ShouldBe(20);
        page.GetProperty("totalCount").GetInt32().ShouldBe(2);
    }

    [Fact]
    public async Task FoundUser_Searching_ShowsOnlyIdAndNickname()
    {
        // Given
        using var client = await SignInWithNickname("Приватный");

        // When
        var page = await Search(client, "?search=приватный");

        // Then
        var user = page.GetProperty("items").EnumerateArray().ShouldHaveSingleItem();
        user.EnumerateObject().Select(property => property.Name).ShouldBe(["id", "nickname"], ignoreOrder: true);
    }

    [Fact]
    public async Task UnderscoreInSearch_Searching_MatchesOnlyUnderscore()
    {
        // Given
        using var client = await SignInWithNickname("wild_card");
        using var other = await SignInWithNickname("wildXcard");

        // When
        var underscore = await Search(client, "?search=wild_card");
        var percent = await Search(client, "?search=wild%25card");

        // Then
        Nicknames(underscore).ShouldBe(["wild_card"]);
        Nicknames(percent).ShouldBeEmpty();
    }

    [Fact]
    public async Task SameNicknames_ReadingPages_ReturnsEveryUserOnce()
    {
        // Given
        using var client = await SignInWithNickname("Тёзка");
        using var second = await SignInWithNickname("Тёзка");
        using var third = await SignInWithNickname("Тёзка");

        // When
        var firstPage = await Search(client, "?search=тёзка&pageSize=2");
        var lastPage = await Search(client, "?search=тёзка&pageSize=2&page=2");

        // Then
        Ids(firstPage).Count.ShouldBe(2);
        Ids(lastPage).Count.ShouldBe(1);
        Ids(firstPage).Concat(Ids(lastPage)).Distinct().Count().ShouldBe(3);
        lastPage.GetProperty("totalCount").GetInt32().ShouldBe(3);
    }

    [Theory]
    [InlineData("")]
    [InlineData("?search=")]
    public async Task NoSearch_RequestingUsers_ReturnsAllUsers(string query)
    {
        // Given
        using var client = await SignInWithNickname("Первый");
        using var second = await SignInWithNickname("Второй");

        // When
        var page = await Search(client, query);

        // Then
        page.GetProperty("totalCount").GetInt32().ShouldBeGreaterThanOrEqualTo(2);
        page.GetProperty("items").GetArrayLength().ShouldBeGreaterThanOrEqualTo(2);
    }

    [Theory]
    [InlineData(1000)]
    [InlineData(int.MaxValue)]
    public async Task PagePastTheEnd_RequestingUsers_ReturnsEmptyItems(int number)
    {
        // Given
        using var client = await SignInWithNickname("Последний");

        // When
        var page = await Search(client, $"?page={number}&pageSize=100");

        // Then
        page.GetProperty("items").GetArrayLength().ShouldBe(0);
        page.GetProperty("totalCount").GetInt32().ShouldBeGreaterThanOrEqualTo(1);
    }

    [Fact]
    public async Task PagingOutOfRange_RequestingUsers_ReturnsEveryFieldError()
    {
        // Given
        using var client = await SignInWithNickname("Листающий");

        // When
        using var response = await client.GetAsync(Users("?page=0&pageSize=101"), Cancellation);

        // Then
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.ReadFieldErrors()).ShouldBe(
            ["page:Common.Paging.PageOutOfRange", "pageSize:Common.Paging.PageSizeOutOfRange"],
            ignoreOrder: true);
    }

    [Fact]
    public async Task NoSession_Searching_ReturnsUnauthorized()
    {
        // Given
        using var client = api.CreateBrowserClient();

        // When
        using var response = await client.GetAsync(Users("?search=ёж"), Cancellation);

        // Then
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    async Task<HttpClient> SignInWithNickname(string nickname)
    {
        var client = await api.CreateCsrfClient();
        await api.RegisterNewUser(client);
        using var response = await client.PutAsJsonAsync(IdentityApi.Me, new { nickname }, Cancellation);
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        return client;
    }

    static async Task<JsonElement> Search(HttpClient client, string query)
    {
        using var response = await client.GetAsync(Users(query), Cancellation);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return await response.ReadJson();
    }

    static Uri Users(string query) => new("/api/users" + query, UriKind.Relative);

    static List<string?> Nicknames(JsonElement page) =>
        [.. page.GetProperty("items").EnumerateArray().Select(user => user.GetProperty("nickname").GetString())];

    static List<Guid> Ids(JsonElement page) =>
        [.. page.GetProperty("items").EnumerateArray().Select(user => user.GetProperty("id").GetGuid())];
}
