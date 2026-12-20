using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace VyatStat.Kernel.Api.OpenApi;

// Types that the API writes as JSON strings, but whose schema has no "type" (a client generator then takes them as
// "any"): enums, written by JsonStringEnumConverter, and DateTimeOffset, written by UtcDateTimeOffsetJsonConverter,
// which the schema generator cannot look into.
sealed class StringSchemaTransformer : IOpenApiSchemaTransformer
{
    public Task TransformAsync(
        OpenApiSchema schema,
        OpenApiSchemaTransformerContext context,
        CancellationToken cancellationToken)
    {
        var type = context.JsonTypeInfo.Type;
        var underlying = Nullable.GetUnderlyingType(type);
        var valueType = underlying ?? type;

        if (valueType.IsEnum || valueType == typeof(DateTimeOffset))
        {
            schema.Type = underlying is null ? JsonSchemaType.String : JsonSchemaType.String | JsonSchemaType.Null;
        }

        if (valueType == typeof(DateTimeOffset))
        {
            schema.Format = "date-time";
        }

        return Task.CompletedTask;
    }
}
