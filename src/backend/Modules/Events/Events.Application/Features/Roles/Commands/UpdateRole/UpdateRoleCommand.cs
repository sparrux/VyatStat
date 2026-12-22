using VyatStat.Events.Domain.Events;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Events.Application.Features.Roles.Commands.UpdateRole;

/// <summary>Replaces the name and the rights of a role; a built-in role keeps its name.</summary>
/// <param name="EventId">The event id.</param>
/// <param name="RoleId">The role id.</param>
/// <param name="Name">The name, 1–50 characters, unique in the event.</param>
/// <param name="Permissions">What the role allows; the user can switch only the rights they have.</param>
public sealed record UpdateRoleCommand(Guid EventId, Guid RoleId, string Name, EventPermissions Permissions)
    : ICommand;
