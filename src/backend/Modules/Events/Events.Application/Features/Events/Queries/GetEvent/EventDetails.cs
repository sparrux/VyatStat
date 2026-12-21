using VyatStat.Events.Domain.Events;

namespace VyatStat.Events.Application.Features.Events.Queries.GetEvent;

/// <summary>Everything about one event, except for its members, roles and applications.</summary>
/// <param name="Id">The event id.</param>
/// <param name="Name">The name.</param>
/// <param name="Description">The description; empty if there is none.</param>
/// <param name="Schedule">When the event takes place.</param>
/// <param name="Status">The status in the life cycle.</param>
/// <param name="Privacy">Who can see the event.</param>
/// <param name="RegistrationStatus">Whether applications are accepted.</param>
/// <param name="RegistrationPolicy">How applications are approved.</param>
/// <param name="CreatedAt">When the event was created.</param>
/// <param name="Access">What the current user may do.</param>
public sealed record EventDetails(
    Guid Id,
    string Name,
    string Description,
    EventSchedule Schedule,
    EventStatus Status,
    EventPrivacy Privacy,
    EventRegistrationStatus RegistrationStatus,
    EventRegistrationPolicy RegistrationPolicy,
    DateTimeOffset CreatedAt,
    EventAccess Access);

/// <summary>The schedule: the moments in UTC and the time zone of the place (ADR-019).</summary>
/// <param name="StartsAt">The start.</param>
/// <param name="EndsAt">The end.</param>
/// <param name="TimeZoneId">The IANA time zone of the place.</param>
public sealed record EventSchedule(DateTimeOffset StartsAt, DateTimeOffset EndsAt, string TimeZoneId);

/// <summary>
/// The rights of the current user in the event, from all of the user's roles. They do not depend on the status: a user
/// with <c>canPublish</c> still cannot publish an event that is not a draft.
/// </summary>
/// <param name="IsMember">The user is a member of the event.</param>
/// <param name="IsCreator">The user is the creator, the only one who can delete the event.</param>
/// <param name="CanEditInfo">Name, description, schedule, privacy and registration policy.</param>
/// <param name="CanPublish">Publishing the event.</param>
/// <param name="CanCancel">Cancelling the event.</param>
/// <param name="CanChangeRegistrationStatus">Opening and closing the registration.</param>
/// <param name="CanManageRegistrations">Approving and rejecting applications.</param>
/// <param name="CanAddActors">Adding members without an application.</param>
/// <param name="CanRemoveActors">Removing members.</param>
/// <param name="CanAssignRoles">Giving roles to members and taking them away.</param>
/// <param name="CanManageRoles">Creating, deleting and changing roles.</param>
public sealed record EventAccess(
    bool IsMember,
    bool IsCreator,
    bool CanEditInfo,
    bool CanPublish,
    bool CanCancel,
    bool CanChangeRegistrationStatus,
    bool CanManageRegistrations,
    bool CanAddActors,
    bool CanRemoveActors,
    bool CanAssignRoles,
    bool CanManageRoles);
