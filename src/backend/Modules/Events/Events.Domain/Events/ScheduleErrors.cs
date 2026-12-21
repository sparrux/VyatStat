using ErrorOr;

namespace VyatStat.Events.Domain.Events;

public static class ScheduleErrors
{
    public static readonly Error TimeZoneUnknown = Error.Validation(
        code: EventsErrorCodes.Schedule.TimeZoneUnknown,
        description: "The time zone is not a known IANA time zone.");

    public static readonly Error StartsAtInvalid = Error.Validation(
        code: EventsErrorCodes.Schedule.StartsAtInvalid,
        description: "The start is not a local time that exists in the time zone.");

    public static readonly Error EndsAtInvalid = Error.Validation(
        code: EventsErrorCodes.Schedule.EndsAtInvalid,
        description: "The end is not a local time that exists in the time zone.");

    public static readonly Error EndsBeforeStart = Error.Validation(
        code: EventsErrorCodes.Schedule.EndsBeforeStart,
        description: "The event must end after it starts.");
}
