using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using VyatStat.Events.Application.Features.Events;
using VyatStat.Events.Domain.Events;
using VyatStat.Events.Infrastructure.Persistence;
using VyatStat.Kernel.Infrastructure.BackgroundJobs;

namespace VyatStat.Events.Infrastructure.BackgroundJobs;

/// <summary>Starts and completes events whose time has come (ADR-009).</summary>
sealed class EventTransitionsJob(
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider,
    ILogger<EventTransitionsJob> logger
) : PeriodicJob(scopeFactory, timeProvider, logger)
{
    readonly TimeProvider _timeProvider = timeProvider;

    protected override TimeSpan Interval => TimeSpan.FromMinutes(1);

    protected override async Task RunAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        var context = services.GetRequiredService<EventsDbContext>();
        var now = _timeProvider.GetUtcNow();

        // The conditions of Event.Start and Event.Complete in SQL.
        var dueIds = await context.Events
            .Where(item =>
                (item.Status == EventStatus.Published && item.Schedule.StartsAt <= now)
                || (item.Status == EventStatus.Ongoing && item.Schedule.EndsAt <= now))
            .Select(item => item.Id)
            .ToListAsync(cancellationToken);

        // Saved one by one: an event that cannot be saved must not hold back the others.
        foreach (var id in dueIds)
        {
            try
            {
                await ApplyTransitionsAsync(context, id, now, cancellationToken);
            }
            catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
            {
                logger.LogError(exception, "Time transitions of event {EventId} failed", id);
            }
            finally
            {
                // Otherwise the next save would repeat the changes that have just failed.
                context.ChangeTracker.Clear();
            }
        }
    }

    async Task ApplyTransitionsAsync(
        EventsDbContext context,
        Guid id,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var item = await context.Events
            .WithParts()
            .FirstOrDefaultAsync(found => found.Id == id, cancellationToken);
        if (item is null)
        {
            return;
        }

        var previous = item.Status;
        item.ApplyTimeTransitions(now);
        if (item.Status == previous)
        {
            return;
        }

        var saved = await context.Save(cancellationToken);
        if (saved.IsError)
        {
            // Someone changed the event at the same moment (ADR-026). If it is still due, the next run takes it.
            logger.LogInformation("Event {EventId} was changed concurrently, its transitions are postponed", id);
            return;
        }

        logger.LogInformation("Event {EventId} moved from {PreviousStatus} to {Status}", id, previous, item.Status);
    }
}
