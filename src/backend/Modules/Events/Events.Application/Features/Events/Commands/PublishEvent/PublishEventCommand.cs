using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Events.Application.Features.Events.Commands.PublishEvent;

/// <summary>Publishes a draft that starts in the future.</summary>
/// <param name="EventId">The event id.</param>
public sealed record PublishEventCommand(Guid EventId) : ICommand;
