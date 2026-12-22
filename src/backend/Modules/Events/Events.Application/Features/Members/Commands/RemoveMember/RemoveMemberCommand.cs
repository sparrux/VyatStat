using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Events.Application.Features.Members.Commands.RemoveMember;

/// <summary>Removes a member from the event; the creator cannot be removed.</summary>
/// <param name="EventId">The event id.</param>
/// <param name="MemberId">The member id, not the user id.</param>
public sealed record RemoveMemberCommand(Guid EventId, Guid MemberId) : ICommand;
