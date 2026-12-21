using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Events.Application.Features.Events.Commands.CancelEvent;

/// <summary>Cancels a published or ongoing event.</summary>
/// <param name="EventId">The event id.</param>
public sealed record CancelEventCommand(Guid EventId) : ICommand;
