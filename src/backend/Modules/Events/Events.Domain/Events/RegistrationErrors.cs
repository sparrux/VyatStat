using ErrorOr;

namespace VyatStat.Events.Domain.Events;

public static class RegistrationErrors
{
    // Also returned when a user tries to cancel an application of someone else.
    public static readonly Error NotFound = Error.NotFound(
        code: EventsErrorCodes.Registration.NotFound,
        description: "The event has no such application, or it belongs to another user.");

    public static readonly Error Closed = Error.Conflict(
        code: EventsErrorCodes.Registration.Closed,
        description: "The registration for the event is closed.");

    public static readonly Error AlreadyMember = Error.Conflict(
        code: EventsErrorCodes.Registration.AlreadyMember,
        description: "The user is already a member of the event.");

    public static readonly Error AlreadyPending = Error.Conflict(
        code: EventsErrorCodes.Registration.AlreadyPending,
        description: "The user already has a pending application for the event.");

    public static readonly Error NotPending = Error.Conflict(
        code: EventsErrorCodes.Registration.NotPending,
        description: "The application is already approved, rejected or cancelled.");
}
