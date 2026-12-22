using ErrorOr;

namespace VyatStat.Events.Domain.Events;

public static class MemberErrors
{
    public static readonly Error NotFound = Error.NotFound(
        code: EventsErrorCodes.Member.NotFound,
        description: "The event has no such member.");

    public static readonly Error UserNotFound = Error.NotFound(
        code: EventsErrorCodes.Member.UserNotFound,
        description: "The user to add does not exist.");

    public static readonly Error AlreadyMember = Error.Conflict(
        code: EventsErrorCodes.Member.AlreadyMember,
        description: "The user is already a member of the event.");

    public static readonly Error CreatorCannotLeave = Error.Conflict(
        code: EventsErrorCodes.Member.CreatorCannotLeave,
        description: "The creator cannot leave the event or be removed from it.");

    public static readonly Error RolesRequired = Error.Validation(
        code: EventsErrorCodes.Member.RolesRequired,
        description: "A member must have at least one role.");
}
