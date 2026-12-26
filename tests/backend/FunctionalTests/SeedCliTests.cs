using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using VyatStat.Api.Cli;
using VyatStat.Api.Cli.Seeding;
using VyatStat.FunctionalTests.Identity;

namespace VyatStat.FunctionalTests;

// The seed command has its own clock, so it runs in a host of its own, as from the command line.
public sealed class SeedCliTests(DevelopmentApiFactory api, ProductionApiFactory production)
    : IClassFixture<DevelopmentApiFactory>, IClassFixture<ProductionApiFactory>
{
    static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task EmptyDatabase_SeedingTwice_UserSeesEventsAndSecondRunFails()
    {
        // Given
        await using var host = api.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(SeedCli.ConfigureServices));

        // When
        var first = await Run(host);
        var second = await Run(host);

        // Then
        first.ShouldBe(0);
        second.ShouldBe(1);

        using var client = await api.CreateCsrfClient();
        using var login = await client.LogIn(SeedUsers.MainLogin, SeedUsers.Password);
        login.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var own = await Read(client, "/api/events?involvement=member&pageSize=100");
        own.EnumerateArray().Select(item => item.GetProperty("status").GetString()).ShouldContain("draft");
        var rafting = (await Read(client, "/api/events?search=сплав")).EnumerateArray().ShouldHaveSingleItem();
        rafting.GetProperty("memberCount").GetInt32().ShouldBe(46);
        var pending = await Read(client, "/api/events?involvement=applied");
        pending.EnumerateArray().ShouldHaveSingleItem();
    }

    [Fact]
    public async Task ProductionHost_Seeding_IsRefused()
    {
        (await Run(production)).ShouldBe(1);
    }

    static async Task<int> Run(WebApplicationFactory<Program> host)
    {
        string[] args = [SeedCli.Name];
        CliCommands.IsInvoked(args).ShouldBeTrue();
        return await CliCommands.Run(host.Services, args, TextWriter.Null);
    }

    static async Task<JsonElement> Read(HttpClient client, string url)
    {
        var page = await client.GetFromJsonAsync<JsonElement>(new Uri(url, UriKind.Relative), Cancellation);
        return page.GetProperty("items");
    }
}
