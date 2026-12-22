using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Events.Application.Features.Roles.Commands.DeleteRole;

/// <summary>Deletes a custom role; the members who had no other role become participants.</summary>
/// <param name="EventId">The event id.</param>
/// <param name="RoleId">The role id.</param>
public sealed record DeleteRoleCommand(Guid EventId, Guid RoleId) : ICommand;
