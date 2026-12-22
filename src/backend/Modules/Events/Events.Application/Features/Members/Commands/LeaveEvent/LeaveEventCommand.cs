using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Events.Application.Features.Members.Commands.LeaveEvent;

/// <summary>Ends the membership of the current user; the creator cannot leave.</summary>
/// <param name="EventId">The event id.</param>
public sealed record LeaveEventCommand(Guid EventId) : ICommand;
