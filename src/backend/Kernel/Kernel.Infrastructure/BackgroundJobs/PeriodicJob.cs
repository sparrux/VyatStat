using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace VyatStat.Kernel.Infrastructure.BackgroundJobs;

/// <summary>
/// A background job that runs every <see cref="Interval"/> (ADR-009): once at startup and then on every tick.
/// </summary>
/// <remarks>
/// <para>
/// Each run gets its own DI scope, so it may use the scoped module <c>DbContext</c> and command handlers. The timer
/// runs on the registered <see cref="TimeProvider"/>. A run that throws is logged and the job keeps running; a run
/// that takes longer than the interval skips the ticks it missed.
/// </para>
/// <para>
/// Register a job with <c>services.AddHostedService&lt;TJob&gt;()</c> after the module <c>DbContext</c>, so the
/// database is migrated before the first run.
/// </para>
/// </remarks>
/// <param name="scopeFactory">Creates a DI scope for each run.</param>
/// <param name="timeProvider">The time source of the timer.</param>
/// <param name="logger">The logger of the derived job.</param>
public abstract class PeriodicJob(
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider,
    ILogger logger) : BackgroundService
{
    /// <summary>
    /// Time between two runs.
    /// </summary>
    protected abstract TimeSpan Interval { get; }

    /// <summary>
    /// Does the work of one run.
    /// </summary>
    /// <param name="services">The services of the scope created for this run.</param>
    /// <param name="cancellationToken">Cancelled when the host stops.</param>
    /// <returns>A task that completes when the run is done.</returns>
    protected abstract Task RunAsync(IServiceProvider services, CancellationToken cancellationToken);

    /// <inheritdoc />
    protected sealed override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval, timeProvider);

        do
        {
            await RunOnceAsync(stoppingToken);
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    internal async Task RunOnceAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();

            await RunAsync(scope.ServiceProvider, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            // One failed run must not stop the job (coding standards: background jobs catch and log).
            logger.LogError(exception, "{JobName} run failed", GetType().Name);
        }
    }
}
