using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(VyatStat.IntegrationTests.PostgresFixture))]

namespace VyatStat.IntegrationTests;

// One PostgreSQL 18 container for the whole test run; test classes keep their data apart by schema or by ids.
public sealed class PostgresFixture : IAsyncLifetime
{
    readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:18.6").Build();

    public string ConnectionString => _container.GetConnectionString();

    public async ValueTask InitializeAsync() => await _container.StartAsync();

    public async ValueTask DisposeAsync() => await _container.DisposeAsync();
}
