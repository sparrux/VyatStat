using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(VyatStat.IntegrationTests.PostgresFixture))]

namespace VyatStat.IntegrationTests;

// One PostgreSQL 18 container for the whole test run; test classes keep their data apart by schema, by ids or by database.
public sealed class PostgresFixture : IAsyncLifetime
{
    readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:18.6").Build();

    public string ConnectionString => _container.GetConnectionString();

    // The host's migrations create the database on startup (ADR-023).
    public string ConnectionStringFor(string database) =>
        new Npgsql.NpgsqlConnectionStringBuilder(ConnectionString) { Database = database }.ConnectionString;

    public async ValueTask InitializeAsync() => await _container.StartAsync();

    public async ValueTask DisposeAsync() => await _container.DisposeAsync();
}
