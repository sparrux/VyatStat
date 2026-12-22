using System.Reflection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace VyatStat.Api.ApiReference;

/// <summary>
/// The build-time run of the host that writes the OpenAPI document for the frontend API client
/// (<c>tools/generators/api-client</c>).
/// </summary>
static class ContractGeneration
{
    // The tool of Microsoft.Extensions.ApiDescription.Server that loads this assembly and starts the host in itself.
    const string ToolName = "GetDocument.Insider";

    public static bool IsRunning => Assembly.GetEntryAssembly()?.GetName().Name == ToolName;

    /// <summary>
    /// Removes the hosted services (migrations, background jobs): there is no database, and the document needs only
    /// the endpoints.
    /// </summary>
    /// <param name="services">The service collection of the host.</param>
    public static void RemoveHostedServices(IServiceCollection services) => services.RemoveAll<IHostedService>();
}
