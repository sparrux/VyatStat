using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using VyatStat.Kernel.Domain;

namespace VyatStat.Kernel.Infrastructure.DomainEvents;

// Dispatches the domain events of tracked aggregates before the changes are saved, so what the handlers change is
// saved in the same transaction (ADR-022). Events raised by handlers are dispatched in the next round.
sealed class DomainEventsInterceptor(DomainEventDispatcher dispatcher) : SaveChangesInterceptor
{
    // Handlers that keep raising events for each other are a bug; stop instead of looping forever.
    internal const int MaxRounds = 10;

    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        if (eventData.Context is { } context && HasEvents(context))
        {
            throw new InvalidOperationException(
                "Aggregates have domain events to dispatch; save the changes with SaveChangesAsync.");
        }

        return result;
    }

    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        if (eventData.Context is { } context)
        {
            await DispatchAsync(context, cancellationToken);
        }

        return result;
    }

    async Task DispatchAsync(DbContext context, CancellationToken cancellationToken)
    {
        for (var round = 0; round < MaxRounds; round++)
        {
            var events = TakeEvents(context);

            if (events.Count == 0)
            {
                return;
            }

            foreach (var domainEvent in events)
            {
                await dispatcher.DispatchAsync(domainEvent, cancellationToken);
            }
        }

        throw new InvalidOperationException(
            $"Domain event handlers still raise events after {MaxRounds} rounds; check them for a cycle.");
    }

    static bool HasEvents(DbContext context) =>
        context.ChangeTracker.Entries<AggregateRoot>().Any(entry => entry.Entity.DomainEvents.Count > 0);

    // Entries() detects changes first, so aggregates attached or changed by handlers are seen too.
    static List<IDomainEvent> TakeEvents(DbContext context)
    {
        var aggregates = context.ChangeTracker.Entries<AggregateRoot>()
            .Select(entry => entry.Entity)
            .Where(aggregate => aggregate.DomainEvents.Count > 0)
            .ToList();

        var events = aggregates.SelectMany(aggregate => aggregate.DomainEvents).ToList();

        foreach (var aggregate in aggregates)
        {
            aggregate.ClearDomainEvents();
        }

        return events;
    }
}
