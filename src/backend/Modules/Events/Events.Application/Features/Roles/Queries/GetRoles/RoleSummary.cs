using VyatStat.Events.Domain.Events;

namespace VyatStat.Events.Application.Features.Roles.Queries.GetRoles;

/// <summary>A role in the list of an event.</summary>
/// <param name="Id">The role id.</param>
/// <param name="Name">The name; for a built-in role the client shows its own text for the kind.</param>
/// <param name="Kind">Which built-in role it is, or a custom one.</param>
/// <param name="Permissions">What the role allows.</param>
public sealed record RoleSummary(Guid Id, string Name, EventRoleKind Kind, RolePermissions Permissions);

/// <summary>What a role allows its members to do.</summary>
/// <param name="CanEditInfo">Name, description, schedule, privacy and registration policy.</param>
/// <param name="CanPublish">Publishing the event.</param>
/// <param name="CanCancel">Cancelling the event.</param>
/// <param name="CanChangeRegistrationStatus">Opening and closing the registration.</param>
/// <param name="CanManageRegistrations">Approving and rejecting applications.</param>
/// <param name="CanAddActors">Adding members without an application.</param>
/// <param name="CanRemoveActors">Removing members.</param>
/// <param name="CanAssignRoles">Giving roles to members and taking them away.</param>
/// <param name="CanManageRoles">Creating, deleting and changing roles.</param>
public sealed record RolePermissions(
    bool CanEditInfo,
    bool CanPublish,
    bool CanCancel,
    bool CanChangeRegistrationStatus,
    bool CanManageRegistrations,
    bool CanAddActors,
    bool CanRemoveActors,
    bool CanAssignRoles,
    bool CanManageRoles)
{
    internal static RolePermissions From(EventPermissions permissions) => new(
        permissions.CanEditInfo,
        permissions.CanPublish,
        permissions.CanCancel,
        permissions.CanChangeRegistrationStatus,
        permissions.CanManageRegistrations,
        permissions.CanAddActors,
        permissions.CanRemoveActors,
        permissions.CanAssignRoles,
        permissions.CanManageRoles);
}
