using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.DependencyInjection;
using VyatStat.Kernel.Api.ErrorHandling;
using VyatStat.Kernel.Api.Json;
using VyatStat.Kernel.Api.OpenApi;

namespace VyatStat.Kernel.Api;

/// <summary>
/// Registers the shared HTTP behaviour of the API in the host.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds <c>ProblemDetails</c> for every error response with a <c>code</c> (a common code by status when the
    /// response has none), the global exception handler (<c>500</c>, <c>Common.Unexpected</c>), the JSON format of
    /// the API conventions (moments in UTC with <c>Z</c>, enums as camelCase strings) and the OpenAPI document
    /// <c>v1</c> with the error response schema on every operation.
    /// </summary>
    /// <remarks>
    /// Call <see cref="ApplicationBuilderExtensions.UseKernelApi"/> on the built application too. The host decides
    /// where the document is served (<c>MapOpenApi</c>).
    /// </remarks>
    /// <param name="services">The service collection of the host.</param>
    /// <returns>The same service collection.</returns>
    public static IServiceCollection AddKernelApi(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddProblemDetails(options =>
            options.CustomizeProblemDetails = ProblemDetailsCustomization.AddDefaultCode);
        services.AddExceptionHandler<UnexpectedExceptionHandler>();
        services.ConfigureHttpJsonOptions(options =>
        {
            // Numbers are numbers: the web defaults also read them from strings, and the contract says "integer | string".
            options.SerializerOptions.NumberHandling = JsonNumberHandling.Strict;
            options.SerializerOptions.Converters.Add(new UtcDateTimeOffsetJsonConverter());
            // Numbers are refused on input too: numeric enum values are not part of the contract.
            options.SerializerOptions.Converters.Add(
                new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false));
        });
        services.AddOpenApi(options =>
        {
            options.AddDocumentTransformer((document, _, _) =>
            {
                document.Info.Title = "VyatStat API";
                return Task.CompletedTask;
            });
            options.AddSchemaTransformer<StringSchemaTransformer>();
            options.AddOperationTransformer<ErrorResponseTransformer>();
        });

        return services;
    }
}
