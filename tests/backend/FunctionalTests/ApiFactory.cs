using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Hosting;
using VyatStat.Kernel.Infrastructure;

namespace VyatStat.FunctionalTests;

/// <summary>
/// The real Api host from <c>Program.cs</c>, in memory, in the given environment, with its own database in the shared
/// PostgreSQL container. Clients use HTTPS: the session and CSRF cookies are <c>Secure</c> (ADR-021).
/// </summary>
public abstract class ApiFactory(PostgresFixture postgres, string environmentName) : WebApplicationFactory<Program>
{
    // A database per host: test classes run in parallel, and each host migrates its database on startup.
    readonly string _database = $"vyatstat_{environmentName.ToLowerInvariant()}_{Guid.CreateVersion7():N}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(environmentName);
        builder.UseSetting(
            $"ConnectionStrings:{HostApplicationBuilderExtensions.DatabaseConnectionName}",
            postgres.ConnectionStringFor(_database));
    }

    /// <summary>A client of the host that keeps cookies, like a browser.</summary>
    public HttpClient CreateBrowserClient() =>
        CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
}

public sealed class DevelopmentApiFactory(PostgresFixture postgres) : ApiFactory(postgres, Environments.Development);

public sealed class ProductionApiFactory(PostgresFixture postgres) : ApiFactory(postgres, Environments.Production);
