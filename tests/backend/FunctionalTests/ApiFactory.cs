using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Hosting;

namespace VyatStat.FunctionalTests;

/// <summary>The real Api host from <c>Program.cs</c>, in memory, in the given environment.</summary>
public abstract class ApiFactory(string environmentName) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder) => builder.UseEnvironment(environmentName);
}

public sealed class DevelopmentApiFactory() : ApiFactory(Environments.Development);

public sealed class ProductionApiFactory() : ApiFactory(Environments.Production);
