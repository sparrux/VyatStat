using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Events.Application.Features.Events.Queries.GetEvent;

/// <summary>Returns an event the signed-in user can see.</summary>
/// <param name="EventId">The event id.</param>
public sealed record GetEventQuery(Guid EventId) : ICommand<EventDetails>;
