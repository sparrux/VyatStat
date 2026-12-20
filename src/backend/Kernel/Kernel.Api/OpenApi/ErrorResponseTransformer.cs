using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace VyatStat.Kernel.Api.OpenApi;

// Endpoints return Results<..., ProblemHttpResult>, and ProblemHttpResult brings no response metadata, so the
// contract would have no errors at all. Any endpoint can answer with an error (validation, no session, 500), and
// which statuses depend on the handler, so every operation gets one "default" response with the error schema.
sealed class ErrorResponseTransformer : IOpenApiOperationTransformer
{
    const string SchemaId = nameof(ErrorResponse);
    const string ProblemJson = "application/problem+json";

    public async Task TransformAsync(
        OpenApiOperation operation,
        OpenApiOperationTransformerContext context,
        CancellationToken cancellationToken)
    {
        var document = context.Document
            ?? throw new InvalidOperationException("The OpenAPI document is not available to the transformer.");

        if (document.Components?.Schemas?.ContainsKey(SchemaId) != true)
        {
            var schema = await context.GetOrCreateSchemaAsync(typeof(ErrorResponse), cancellationToken: cancellationToken);
            document.AddComponent(SchemaId, schema);
        }

        operation.Responses ??= [];
        operation.Responses["default"] = new OpenApiResponse
        {
            Description = "Ошибка (ProblemDetails с кодом ошибки)",
            Content = new Dictionary<string, OpenApiMediaType>
            {
                [ProblemJson] = new() { Schema = new OpenApiSchemaReference(SchemaId, document) },
            },
        };
    }
}
