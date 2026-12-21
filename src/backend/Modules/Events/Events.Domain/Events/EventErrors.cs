using ErrorOr;

namespace VyatStat.Events.Domain.Events;

public static class EventErrors
{
    // Also returned to users who must not know that the event exists (API conventions, "Скрытые ресурсы").
    public static readonly Error NotFound = Error.NotFound(
        code: EventsErrorCodes.Event.NotFound,
        description: "The event does not exist, is deleted or is hidden from the user.");

    public static readonly Error Forbidden = Error.Forbidden(
        code: EventsErrorCodes.Event.Forbidden,
        description: "The user's roles in the event do not allow this action.");

    public static readonly Error NotDraft = Error.Conflict(
        code: EventsErrorCodes.Event.NotDraft,
        description: "Only a draft can be published.");

    public static readonly Error StartsInPast = Error.Conflict(
        code: EventsErrorCodes.Event.StartsInPast,
        description: "A published event must start in the future.");

    public static readonly Error NotCancellable = Error.Conflict(
        code: EventsErrorCodes.Event.NotCancellable,
        description: "Only a published or ongoing event can be cancelled.");

    public static readonly Error ReadOnly = Error.Conflict(
        code: EventsErrorCodes.Event.ReadOnly,
        description: "A completed or cancelled event cannot be changed.");

    public static readonly Error OnlyDescriptionEditable = Error.Conflict(
        code: EventsErrorCodes.Event.OnlyDescriptionEditable,
        description: "Only the description of an ongoing event can be changed.");

    // Returned by the storage and not by the aggregate (ADR-026).
    public static readonly Error ChangedConcurrently = Error.Conflict(
        code: EventsErrorCodes.Event.ChangedConcurrently,
        description: "Another request changed the event at the same time.");
}
