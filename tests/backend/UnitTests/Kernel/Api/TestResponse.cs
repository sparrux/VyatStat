using System.Text.Json;
using Microsoft.AspNetCore.Http;

namespace VyatStat.UnitTests.Kernel.Api;

// A response written to a DefaultHttpContext, read back for assertions.
sealed record TestResponse(int Status, string? ContentType, string? Location, string Body)
{
    public JsonElement Json => JsonDocument.Parse(Body).RootElement;

    public static async Task<TestResponse> ReadAsync(HttpContext context)
    {
        context.Response.Body.Position = 0;
        using var reader = new StreamReader(context.Response.Body);
        var body = await reader.ReadToEndAsync();

        return new TestResponse(
            context.Response.StatusCode,
            context.Response.ContentType,
            context.Response.Headers.Location.ToString(),
            body);
    }
}
