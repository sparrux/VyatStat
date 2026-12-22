using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using VyatStat.Kernel.Api.Requests;

namespace VyatStat.Kernel.Api.OpenApi;

// Types that the API writes as JSON strings, but whose schema has no "type" (a client generator then takes them as
// "any"): enums, written by JsonStringEnumConverter, and DateTimeOffset, written by UtcDateTimeOffsetJsonConverter,
// which the schema generator cannot look into. Also the names of an enum in the query string (EnumParameter).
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

        // The API explorer describes a type with TryParse as a plain string, so the names are added here.
        var parameterType = context.ParameterDescription?.ParameterDescriptor?.ParameterType;
        var queryType = parameterType is null ? null : Nullable.GetUnderlyingType(parameterType) ?? parameterType;

        if (queryType is { IsGenericType: true } && queryType.GetGenericTypeDefinition() == typeof(EnumParameter<>))
        {
            schema.Type = JsonSchemaType.String;
            schema.Enum =
            [
                .. Enum.GetNames(queryType.GetGenericArguments()[0])
                    .Select(name => JsonValue.Create(JsonNamingPolicy.CamelCase.ConvertName(name))),
            ];
        }

        return Task.CompletedTask;
    }
}
