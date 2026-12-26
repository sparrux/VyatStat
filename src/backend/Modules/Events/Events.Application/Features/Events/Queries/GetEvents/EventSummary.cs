using VyatStat.Events.Application.Features.Events.Queries.GetEvent;
using VyatStat.Events.Domain.Events;

namespace VyatStat.Events.Application.Features.Events.Queries.GetEvents;

/// <summary>An event in a list.</summary>
/// <param name="Id">The event id.</param>
/// <param name="Name">The name.</param>
/// <param name="Schedule">When the event takes place.</param>
/// <param name="Status">The status in the life cycle.</param>
/// <param name="Privacy">Who can see the event.</param>
/// <param name="RegistrationStatus">Whether applications are accepted.</param>
/// <param name="CreatedAt">When the event was created.</param>
/// <param name="IsMember">The current user is a member of the event.</param>
/// <param name="MemberCount">The number of members, the creator included.</param>
public sealed record EventSummary(
    Guid Id,
    string Name,
    EventSchedule Schedule,
    EventStatus Status,
    EventPrivacy Privacy,
    EventRegistrationStatus RegistrationStatus,
    DateTimeOffset CreatedAt,
    bool IsMember,
    int MemberCount);
