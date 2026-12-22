using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Events.Application.Features.Members.Commands.AddMember;

/// <summary>Adds a user to the event as a participant without an application and returns the member id.</summary>
/// <param name="EventId">The event id.</param>
/// <param name="UserId">The user to add.</param>
public sealed record AddMemberCommand(Guid EventId, Guid UserId) : ICommand<Guid>;
