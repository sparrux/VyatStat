using Microsoft.EntityFrameworkCore;

namespace VyatStat.Kernel.Infrastructure.Persistence;

/// <summary>
/// Provider options of a module context.
/// </summary>
public static class ModuleDbContextOptions
{
    /// <summary>
    /// Name of the migrations history table, created in the schema of each module.
    /// </summary>
    public const string MigrationsHistoryTable = "__ef_migrations_history";

    /// <summary>
    /// Configures PostgreSQL the way <see cref="HostApplicationBuilderExtensions.AddModuleDbContext{TContext}"/> does:
    /// snake_case names and the migrations history table in the module schema.
    /// </summary>
    /// <remarks>
    /// The model depends on these options, so a design-time factory (<c>IDesignTimeDbContextFactory</c>) uses this
    /// method too; it passes <see langword="null"/> as the connection string, which <c>dotnet ef</c> does not need.
    /// </remarks>
    /// <typeparam name="TContext">The module context.</typeparam>
    /// <param name="options">The options builder.</param>
    /// <param name="connectionString">The connection string, or <see langword="null"/> at design time.</param>
    /// <returns>The same options builder.</returns>
    public static DbContextOptionsBuilder UseModuleDatabase<TContext>(
        this DbContextOptionsBuilder options,
        string? connectionString)
        where TContext : DbContext, IModuleDbContext
    {
        ArgumentNullException.ThrowIfNull(options);

        var configured = connectionString is null
            ? options.UseNpgsql(npgsql => npgsql.MigrationsHistoryTable(MigrationsHistoryTable, TContext.Schema))
            : options.UseNpgsql(
                connectionString,
                npgsql => npgsql.MigrationsHistoryTable(MigrationsHistoryTable, TContext.Schema));

        return configured.UseSnakeCaseNamingConvention();
    }
}
