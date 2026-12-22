namespace VyatStat.Events.Domain.Events;

/// <summary>What a role allows its members to do in the event, one flag per right (ADR-004).</summary>
/// <remarks>Deleting the event is not a flag: only the creator can do it.</remarks>
public sealed record EventPermissions
{
    public static readonly EventPermissions None = new();

    public static readonly EventPermissions All = new()
    {
        CanEditInfo = true,
        CanPublish = true,
        CanCancel = true,
        CanChangeRegistrationStatus = true,
        CanManageRegistrations = true,
        CanAddActors = true,
        CanRemoveActors = true,
        CanAssignRoles = true,
        CanManageRoles = true,
    };

    /// <summary>Every right, for the rules that compare whole sets. A new flag must be added here too.</summary>
    internal static readonly IReadOnlyList<Func<EventPermissions, bool>> Rights =
    [
        permissions => permissions.CanEditInfo,
        permissions => permissions.CanPublish,
        permissions => permissions.CanCancel,
        permissions => permissions.CanChangeRegistrationStatus,
        permissions => permissions.CanManageRegistrations,
        permissions => permissions.CanAddActors,
        permissions => permissions.CanRemoveActors,
        permissions => permissions.CanAssignRoles,
        permissions => permissions.CanManageRoles,
    ];

    /// <summary>Name, description, schedule, privacy and registration policy.</summary>
    public bool CanEditInfo { get; init; }

    public bool CanPublish { get; init; }

    public bool CanCancel { get; init; }

    public bool CanChangeRegistrationStatus { get; init; }

    public bool CanManageRegistrations { get; init; }

    public bool CanAddActors { get; init; }

    public bool CanRemoveActors { get; init; }

    /// <summary>Giving roles to members and taking them away.</summary>
    public bool CanAssignRoles { get; init; }

    /// <summary>Creating and deleting roles and changing their permissions.</summary>
    public bool CanManageRoles { get; init; }
}
