using VyatStat.Events.Application.Features.Events.Queries.GetEvent;

namespace VyatStat.Events.Application.Features.Events.Abstractions;

/// <summary>Read models of events, implemented by the module's infrastructure.</summary>
interface IEventReader
{
    /// <summary>
    /// Reads an event, or returns <see langword="null"/> if it does not exist, is deleted or is hidden from the user.
    /// </summary>
    Task<EventDetails?> GetDetails(Guid eventId, Guid userId, CancellationToken cancellationToken);
}
