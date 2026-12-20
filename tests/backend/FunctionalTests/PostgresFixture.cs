using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(VyatStat.FunctionalTests.PostgresFixture))]

namespace VyatStat.FunctionalTests;

// One PostgreSQL 18 container for the whole test run; every host gets its own database in it.
public sealed class PostgresFixture : IAsyncLifetime
{
    readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:18.6").Build();

    // The host's migrations create the database on startup (ADR-023).
    public string ConnectionStringFor(string database) =>
        new Npgsql.NpgsqlConnectionStringBuilder(_container.GetConnectionString()) { Database = database }.ConnectionString;

    public async ValueTask InitializeAsync() => await _container.StartAsync();

    public async ValueTask DisposeAsync() => await _container.DisposeAsync();
}
