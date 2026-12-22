using System.Net;
using VyatStat.FunctionalTests.Identity;
using VyatStat.Kernel.Api.Antiforgery;

namespace VyatStat.FunctionalTests;

// The host behind Caddy, which ends HTTPS and forwards plain HTTP (infrastructure/compose/docker-compose.yml).
public sealed class ReverseProxyTests(ProductionApiFactory production) : IClassFixture<ProductionApiFactory>
{
    [Fact]
    public async Task HttpsEndedByProxy_RequestingCsrfToken_IssuesSecureCookies()
    {
        // Given: ASPNETCORE_FORWARDEDHEADERS_ENABLED=true without its prefix, as the host reads it
        await using var host = production.WithWebHostBuilder(builder => builder.UseSetting("FORWARDEDHEADERS_ENABLED", "true"));
        using var client = host.CreateDefaultClient(new Uri("http://api:8080"));
        using var request = new HttpRequestMessage(HttpMethod.Get, IdentityApi.Antiforgery);
        request.Headers.Add("X-Forwarded-Proto", "https");

        // When
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        // Then
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var cookies = response.Headers.GetValues("Set-Cookie").ToList();
        cookies.ShouldContain(cookie => cookie.StartsWith(AntiforgeryTokens.CookieName + "=", StringComparison.Ordinal));
        cookies.ShouldAllBe(cookie => cookie.Contains("secure", StringComparison.OrdinalIgnoreCase));
    }
}
