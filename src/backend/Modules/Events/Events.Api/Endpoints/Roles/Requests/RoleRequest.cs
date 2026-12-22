using System.Text.Json.Serialization;
using VyatStat.Events.Domain.Events;

namespace VyatStat.Events.Api.Endpoints.Roles.Requests;

/// <summary>The role form, the same for creating and updating.</summary>
/// <param name="Name">The name, 1–50 characters, unique in the event; a built-in role keeps its own.</param>
/// <param name="Permissions">What the role allows.</param>
public sealed record RoleRequest(string Name, [property: JsonRequired] RolePermissionsRequest Permissions);

/// <summary>What the role allows.</summary>
/// <remarks>Every flag is required in the JSON: otherwise a forgotten one would silently take the right away.</remarks>
/// <param name="CanEditInfo">Name, description, schedule, privacy and registration policy.</param>
/// <param name="CanPublish">Publishing the event.</param>
/// <param name="CanCancel">Cancelling the event.</param>
/// <param name="CanChangeRegistrationStatus">Opening and closing the registration.</param>
/// <param name="CanManageRegistrations">Approving and rejecting applications.</param>
/// <param name="CanAddActors">Adding members without an application.</param>
/// <param name="CanRemoveActors">Removing members.</param>
/// <param name="CanAssignRoles">Giving roles to members and taking them away.</param>
/// <param name="CanManageRoles">Creating, deleting and changing roles.</param>
public sealed record RolePermissionsRequest(
    [property: JsonRequired] bool CanEditInfo,
    [property: JsonRequired] bool CanPublish,
    [property: JsonRequired] bool CanCancel,
    [property: JsonRequired] bool CanChangeRegistrationStatus,
    [property: JsonRequired] bool CanManageRegistrations,
    [property: JsonRequired] bool CanAddActors,
    [property: JsonRequired] bool CanRemoveActors,
    [property: JsonRequired] bool CanAssignRoles,
    [property: JsonRequired] bool CanManageRoles)
{
    internal EventPermissions ToPermissions() => new()
    {
        CanEditInfo = CanEditInfo,
        CanPublish = CanPublish,
        CanCancel = CanCancel,
        CanChangeRegistrationStatus = CanChangeRegistrationStatus,
        CanManageRegistrations = CanManageRegistrations,
        CanAddActors = CanAddActors,
        CanRemoveActors = CanRemoveActors,
        CanAssignRoles = CanAssignRoles,
        CanManageRoles = CanManageRoles,
    };
}
