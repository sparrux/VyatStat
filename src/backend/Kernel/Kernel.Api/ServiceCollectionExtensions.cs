using Microsoft.Extensions.DependencyInjection;
using VyatStat.Kernel.Api.ErrorHandling;
using VyatStat.Kernel.Api.Json;

namespace VyatStat.Kernel.Api;

/// <summary>
/// Registers the shared HTTP behaviour of the API in the host.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds <c>ProblemDetails</c> for every error response with a <c>code</c> (a common code by status when the
    /// response has none), the global exception handler (<c>500</c>, <c>Common.Unexpected</c>) and the JSON format of
    /// the API conventions (moments in UTC with <c>Z</c>).
    /// </summary>
    /// <remarks>Call <see cref="ApplicationBuilderExtensions.UseKernelApi"/> on the built application too.</remarks>
    /// <param name="services">The service collection of the host.</param>
    /// <returns>The same service collection.</returns>
    public static IServiceCollection AddKernelApi(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddProblemDetails(options =>
            options.CustomizeProblemDetails = ProblemDetailsCustomization.AddDefaultCode);
        services.AddExceptionHandler<UnexpectedExceptionHandler>();
        services.ConfigureHttpJsonOptions(options =>
            options.SerializerOptions.Converters.Add(new UtcDateTimeOffsetJsonConverter()));

        return services;
    }
}
