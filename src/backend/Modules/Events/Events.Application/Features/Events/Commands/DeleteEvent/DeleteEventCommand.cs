using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Events.Application.Features.Events.Commands.DeleteEvent;

/// <summary>Deletes the event softly; only its creator can do it.</summary>
/// <param name="EventId">The event id.</param>
public sealed record DeleteEventCommand(Guid EventId) : ICommand;
