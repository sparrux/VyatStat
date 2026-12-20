using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using VyatStat.Kernel.Infrastructure.DomainEvents;
using VyatStat.Kernel.Infrastructure.Persistence;

namespace VyatStat.Kernel.Infrastructure;

/// <summary>
/// Registers the database of a module.
/// </summary>
public static class HostApplicationBuilderExtensions
{
    /// <summary>
    /// Name of the connection string of the application database; every module has its own schema in it.
    /// </summary>
    public const string DatabaseConnectionName = "vyatstat";

    /// <summary>
    /// Name of the migrations history table, created in the schema of each module.
    /// </summary>
    public const string MigrationsHistoryTable = "__ef_migrations_history";

    /// <summary>
    /// Registers a module context on PostgreSQL and applies its migrations when the host starts.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The context is scoped and uses snake_case names. Before the changes are saved, its interceptors dispatch the
    /// domain events of tracked aggregates and turn deletes of <c>ISoftDeletable</c> entities into soft deletes; the
    /// time comes from the registered <see cref="TimeProvider"/>. Aspire adds connection retries, a health check and
    /// tracing.
    /// </para>
    /// <para>
    /// The connection string <paramref name="connectionName"/> is read when the context is created; <c>dotnet ef</c>
    /// does not need it. Saving changes with domain events to dispatch needs <c>SaveChangesAsync</c>.
    /// </para>
    /// </remarks>
    /// <typeparam name="TContext">The module context, usually a <see cref="ModuleDbContext"/>.</typeparam>
    /// <param name="builder">The host builder.</param>
    /// <param name="connectionName">Name of the connection string.</param>
    /// <returns>The same host builder.</returns>
    public static IHostApplicationBuilder AddModuleDbContext<TContext>(
        this IHostApplicationBuilder builder,
        string connectionName = DatabaseConnectionName)
        where TContext : DbContext
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionName);

        var services = builder.Services;

        services.TryAddSingleton(TimeProvider.System);
        services.TryAddScoped<DomainEventDispatcher>();
        services.TryAddScoped<DomainEventsInterceptor>();
        services.TryAddScoped<SoftDeleteInterceptor>();

        services.AddDbContext<TContext>((provider, options) =>
        {
            var connectionString = provider.GetRequiredService<IConfiguration>().GetConnectionString(connectionName);

            if (connectionString is null && !EF.IsDesignTime)
            {
                throw new InvalidOperationException($"Connection string '{connectionName}' is not configured.");
            }

            // Domain events go first: what their handlers delete is then soft-deleted too.
            options
                .UseModuleDatabase(connectionString)
                .AddInterceptors(
                    provider.GetRequiredService<DomainEventsInterceptor>(),
                    provider.GetRequiredService<SoftDeleteInterceptor>());
        });

        builder.EnrichNpgsqlDbContext<TContext>();

        services.AddHostedService<DatabaseMigrator<TContext>>();

        return builder;
    }
}
