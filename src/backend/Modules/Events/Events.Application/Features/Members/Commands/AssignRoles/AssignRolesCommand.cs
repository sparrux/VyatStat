using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Events.Application.Features.Members.Commands.AssignRoles;

/// <summary>Replaces the roles of a member; the creator role cannot be given or taken away.</summary>
/// <param name="EventId">The event id.</param>
/// <param name="MemberId">The member id, not the user id.</param>
/// <param name="RoleIds">All roles the member must have, at least one.</param>
public sealed record AssignRolesCommand(Guid EventId, Guid MemberId, IReadOnlyList<Guid> RoleIds) : ICommand;
