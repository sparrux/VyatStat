using Microsoft.EntityFrameworkCore;
using Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure;

namespace VyatStat.Kernel.Infrastructure.Persistence;

// Provider options shared by the runtime registration and design-time factories: the model depends on them
// (snake_case names), so both must build the same model.
static class ModuleDbContextOptions
{
    public static DbContextOptionsBuilder UseModuleDatabase(
        this DbContextOptionsBuilder options,
        string? connectionString)
    {
        // dotnet ef builds the context without a database; the connection string is then not needed.
        var configured = connectionString is null
            ? options.UseNpgsql(ConfigureNpgsql)
            : options.UseNpgsql(connectionString, ConfigureNpgsql);

        return configured.UseSnakeCaseNamingConvention();
    }

    static void ConfigureNpgsql(NpgsqlDbContextOptionsBuilder npgsql) =>
        npgsql.MigrationsHistoryTable(HostApplicationBuilderExtensions.MigrationsHistoryTable);
}
