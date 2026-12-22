using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using VyatStat.Kernel.Api;
using VyatStat.Kernel.Api.Requests;
using VyatStat.Kernel.Api.Responses;

namespace VyatStat.UnitTests.Kernel.Api;

// The OpenAPI document of an in-memory host after AddKernelApi, with one endpoint shaped like a module endpoint.
public sealed class OpenApiDocumentTests : IAsyncLifetime
{
    WebApplication _app = null!;
    JsonElement _document;

    public async ValueTask InitializeAsync()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddKernelApi();

        _app = builder.Build();
        _app.MapOpenApi();
        _app.MapGet("/api/samples/{sampleId:guid}", (Guid sampleId) => TypedResults.Ok(new Sample(
                sampleId, SampleStatus.InProgress, null, DateTimeOffset.UnixEpoch, null, 0)))
            .WithName("GetSample");
        _app.MapGet("/api/samples", (EnumParameter<SampleStatus>? status = null, string? search = null) =>
                TypedResults.Ok(status is null ? "none" : status.Value.Value.ToString()))
            .WithName("GetSamples");
        await _app.StartAsync();

        var json = await _app.GetTestClient().GetStringAsync(new Uri("/openapi/v1.json", UriKind.Relative));
        _document = JsonDocument.Parse(json).RootElement;
    }

    public async ValueTask DisposeAsync() => await _app.DisposeAsync();

    JsonElement Schema(string name) => _document.GetProperty("components").GetProperty("schemas").GetProperty(name);

    JsonElement SampleProperty(string name) => Schema(nameof(Sample)).GetProperty("properties").GetProperty(name);

    static string[] Strings(JsonElement array) => [.. array.EnumerateArray().Select(item => item.GetString()!)];

    [Fact]
    public void Document_Generating_HasApiTitle()
    {
        _document.GetProperty("info").GetProperty("title").GetString().ShouldBe("VyatStat API");
    }

    [Fact]
    public void EnumProperty_Generating_IsStringSchemaWithCamelCaseValues()
    {
        var schema = Schema(nameof(SampleStatus));

        schema.GetProperty("type").GetString().ShouldBe("string");
        Strings(schema.GetProperty("enum")).ShouldBe(["draft", "inProgress"]);
    }

    [Fact]
    public void EnumQueryParameter_Generating_IsStringSchemaWithCamelCaseValues()
    {
        var parameters = _document.GetProperty("paths").GetProperty("/api/samples").GetProperty("get")
            .GetProperty("parameters").EnumerateArray()
            .ToDictionary(item => item.GetProperty("name").GetString()!, item => item.GetProperty("schema"));

        parameters["status"].GetProperty("type").GetString().ShouldBe("string");
        Strings(parameters["status"].GetProperty("enum")).ShouldBe(["draft", "inProgress"]);
        parameters["search"].TryGetProperty("enum", out _).ShouldBeFalse();
    }

    [Theory]
    [InlineData("", "\"none\"")]
    [InlineData("?status=inProgress", "\"InProgress\"")]
    public async Task EnumQueryParameter_Requesting_CamelCaseNameIsRead(string query, string expected)
    {
        var body = await _app.GetTestClient().GetStringAsync(
            new Uri($"/api/samples{query}", UriKind.Relative), TestContext.Current.CancellationToken);

        body.ShouldBe(expected);
    }

    [Theory]
    [InlineData("InProgress")]
    [InlineData("1")]
    [InlineData("lost")]
    public async Task OtherTextOfEnumQueryParameter_Requesting_ReturnsBadRequest(string text)
    {
        using var response = await _app.GetTestClient().GetAsync(
            new Uri($"/api/samples?status={text}", UriKind.Relative), TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public void MomentProperty_Generating_IsStringDateTime()
    {
        var schema = SampleProperty("startsAt");

        schema.GetProperty("type").GetString().ShouldBe("string");
        schema.GetProperty("format").GetString().ShouldBe("date-time");
    }

    [Fact]
    public void NullableMomentProperty_Generating_IsNullableStringDateTime()
    {
        var schema = SampleProperty("endsAt");

        Strings(schema.GetProperty("type")).ShouldBe(["null", "string"], ignoreOrder: true);
        schema.GetProperty("format").GetString().ShouldBe("date-time");
    }

    [Fact]
    public void IntegerProperty_Generating_IsIntegerOnly()
    {
        SampleProperty("count").GetProperty("type").GetString().ShouldBe("integer");
    }

    [Fact]
    public void Operation_Generating_HasDefaultErrorResponse()
    {
        var response = _document.GetProperty("paths").GetProperty("/api/samples/{sampleId}").GetProperty("get")
            .GetProperty("responses").GetProperty("default");

        response.GetProperty("content").GetProperty("application/problem+json").GetProperty("schema")
            .GetProperty("$ref").GetString().ShouldBe("#/components/schemas/ErrorResponse");
    }

    [Fact]
    public void ErrorResponse_Generating_RequiresOnlyMembersEveryErrorHas()
    {
        var schema = Schema("ErrorResponse");

        Strings(schema.GetProperty("required")).ShouldBe(
            ["type", "title", "status", ProblemDetailsKeys.Code, "traceId"], ignoreOrder: true);
        schema.GetProperty("properties").EnumerateObject().Select(property => property.Name).ShouldBe(
            ["type", "title", "status", "detail", ProblemDetailsKeys.Code, "params", "errors", "traceId"],
            ignoreOrder: true);
    }

    [Fact]
    public void ValidationErrors_Generating_DescribeErrorItems()
    {
        var items = Schema("ErrorResponse").GetProperty("properties").GetProperty("errors").GetProperty("items");

        Strings(items.GetProperty("required")).ShouldBe(["field", "code", "params"], ignoreOrder: true);
    }

    sealed record Sample(
        Guid Id,
        SampleStatus Status,
        string? Note,
        DateTimeOffset StartsAt,
        DateTimeOffset? EndsAt,
        int Count);

    enum SampleStatus
    {
        Draft,
        InProgress,
    }
}
