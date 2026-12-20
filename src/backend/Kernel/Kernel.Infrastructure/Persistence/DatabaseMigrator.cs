using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace VyatStat.Kernel.Infrastructure.Persistence;

// Applies the pending migrations of a module context when the host starts, before the API serves requests
// (ADR-023). Hosted services registered before the web server start first, and StartAsync blocks until it is done.
sealed class DatabaseMigrator<TContext>(
    IServiceScopeFactory scopeFactory,
    ILogger<DatabaseMigrator<TContext>> logger) : IHostedService
    where TContext : DbContext
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<TContext>();

        var pending = (await context.Database.GetPendingMigrationsAsync(cancellationToken)).ToList();

        if (pending.Count == 0)
        {
            PersistenceLog.UpToDate(logger, typeof(TContext).Name);

            return;
        }

        await context.Database.MigrateAsync(cancellationToken);

        PersistenceLog.Migrated(logger, typeof(TContext).Name, pending);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
