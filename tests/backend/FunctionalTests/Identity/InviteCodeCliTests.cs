using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using VyatStat.Api.Cli;

namespace VyatStat.FunctionalTests.Identity;

// A class of its own: a new code replaces the one other tests register with.
public sealed class InviteCodeCliTests(DevelopmentApiFactory api) : IClassFixture<DevelopmentApiFactory>
{
    [Fact]
    public async Task SiteUrl_GeneratingInviteCode_PrintsLinkWithWorkingCode()
    {
        // Given
        await using var host = WithSiteUrl("https://example.org");
        using var client = await host.CreateCsrfClient();

        // When
        var (exitCode, output) = await Run(host, "generate");

        // Then
        exitCode.ShouldBe(0);
        const string Page = "https://example.org/register#code=";
        output.ShouldStartWith(Page);
        using var response = await client.PostAsJsonAsync(
            IdentityApi.Register,
            IdentityApi.RegistrationForm(output[Page.Length..], IdentityApi.NewLogin()),
            TestContext.Current.CancellationToken);
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task GeneratedInviteCode_ShowingIt_PrintsSameLink()
    {
        // Given
        await using var host = WithSiteUrl("https://example.org");
        var (_, generated) = await Run(host, "generate");

        // When
        var (exitCode, shown) = await Run(host, "show");

        // Then
        exitCode.ShouldBe(0);
        shown.ShouldBe(generated);
    }

    [Fact]
    public async Task NoSiteUrl_GeneratingInviteCode_KeepsOldCode()
    {
        // Given
        await using var host = WithSiteUrl("https://example.org");
        var (_, before) = await Run(host, "generate");
        await using var hostWithoutUrl = WithSiteUrl("");

        // When
        var (exitCode, output) = await Run(hostWithoutUrl, "generate");

        // Then
        exitCode.ShouldBe(1);
        output.ShouldBeEmpty();
        (await Run(host, "show")).Output.ShouldBe(before);
    }

    WebApplicationFactory<Program> WithSiteUrl(string url) =>
        api.WithWebHostBuilder(builder => builder.UseSetting(InviteCodeCli.SiteUrlKey, url));

    static async Task<(int ExitCode, string Output)> Run(WebApplicationFactory<Program> host, string command)
    {
        await using var output = new StringWriter();
        var exitCode = await InviteCodeCli.Run(host.Services, ["invite-code", command], output);
        return (exitCode, output.ToString().Trim());
    }
}
