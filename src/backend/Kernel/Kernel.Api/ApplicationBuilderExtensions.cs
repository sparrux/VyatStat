using Microsoft.AspNetCore.Builder;

namespace VyatStat.Kernel.Api;

/// <summary>
/// Adds the shared HTTP middleware of the API to the host's pipeline.
/// </summary>
public static class ApplicationBuilderExtensions
{
    /// <summary>
    /// Turns unhandled exceptions and empty error responses (unknown route, wrong method) into <c>ProblemDetails</c>.
    /// Call it first, before the endpoints are mapped, in every environment.
    /// </summary>
    /// <param name="app">The application builder.</param>
    /// <returns>The same application builder.</returns>
    public static IApplicationBuilder UseKernelApi(this IApplicationBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        app.UseExceptionHandler();
        app.UseStatusCodePages();

        return app;
    }
}
