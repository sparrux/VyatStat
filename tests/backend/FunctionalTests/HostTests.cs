using System.Net;
using System.Text.Json;
using VyatStat.Kernel.Api.Responses;

namespace VyatStat.FunctionalTests;

// Smoke tests of the host as it is wired in Program.cs: health endpoints, the contract by environment, errors.
public sealed class HostTests(DevelopmentApiFactory development, ProductionApiFactory production)
    : IClassFixture<DevelopmentApiFactory>, IClassFixture<ProductionApiFactory>
{
    static readonly Uri _openApiDocument = new("/openapi/v1.json", UriKind.Relative);
    static readonly Uri _scalar = new("/scalar", UriKind.Relative);

    [Theory]
    [InlineData("/health")]
    [InlineData("/alive")]
    public async Task AnyEnvironment_RequestingHealthEndpoint_ReturnsHealthy(string path)
    {
        // Given
        using var client = development.CreateClient();

        // When
        using var response = await client.GetAsync(new Uri(path, UriKind.Relative), TestContext.Current.CancellationToken);

        // Then
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).ShouldBe("Healthy");
    }

    [Fact]
    public async Task Development_RequestingOpenApiDocument_ReturnsDocument()
    {
        // Given
        using var client = development.CreateClient();

        // When
        using var response = await client.GetAsync(_openApiDocument, TestContext.Current.CancellationToken);

        // Then
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var document = await ReadJsonAsync(response);
        document.GetProperty("info").GetProperty("title").GetString().ShouldBe("VyatStat API");
    }

    [Fact]
    public async Task Development_RequestingScalar_ReturnsPage()
    {
        // Given
        using var client = development.CreateClient();

        // When
        using var response = await client.GetAsync(_scalar, TestContext.Current.CancellationToken);

        // Then
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("text/html");
    }

    [Theory]
    [InlineData("/openapi/v1.json")]
    [InlineData("/scalar")]
    [InlineData("/scalar-config.js")]
    public async Task Production_RequestingContractOrScalar_ReturnsNotFound(string path)
    {
        // Given
        using var client = production.CreateClient();

        // When
        using var response = await client.GetAsync(new Uri(path, UriKind.Relative), TestContext.Current.CancellationToken);

        // Then
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task UnknownRoute_Requesting_ReturnsNotFoundProblemDetails()
    {
        // Given
        using var client = development.CreateClient();

        // When
        using var response = await client.GetAsync(new Uri("/api/unknown", UriKind.Relative), TestContext.Current.CancellationToken);

        // Then
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
        var problem = await ReadJsonAsync(response);
        problem.GetProperty("code").GetString().ShouldBe(CommonErrorCodes.NotFound);
        problem.GetProperty("traceId").GetString().ShouldNotBeNullOrEmpty();
    }

    static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response)
    {
        await using var stream = await response.Content.ReadAsStreamAsync(TestContext.Current.CancellationToken);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: TestContext.Current.CancellationToken);

        return document.RootElement.Clone();
    }
}
