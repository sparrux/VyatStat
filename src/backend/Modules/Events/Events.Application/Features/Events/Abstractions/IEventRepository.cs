using ErrorOr;
using VyatStat.Events.Domain.Events;

namespace VyatStat.Events.Application.Features.Events.Abstractions;

/// <summary>Storage of the event aggregate for commands, implemented by the module's infrastructure.</summary>
interface IEventRepository
{
    /// <summary>
    /// Loads the whole aggregate for a change, or returns <see langword="null"/> if the event does not exist or is
    /// deleted. Deleted members and roles are not loaded.
    /// </summary>
    Task<Event?> Find(Guid eventId, CancellationToken cancellationToken);

    /// <summary>Adds a new event; it is stored by <see cref="Save"/>.</summary>
    void Add(Event newEvent);

    /// <summary>
    /// Saves the added and changed events, or saves nothing and returns <see cref="EventErrors.ChangedConcurrently"/> if
    /// an event was changed by someone else after it was loaded (ADR-026).
    /// </summary>
    Task<ErrorOr<Success>> Save(CancellationToken cancellationToken);
}
