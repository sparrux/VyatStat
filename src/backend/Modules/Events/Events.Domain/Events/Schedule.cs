using ErrorOr;

namespace VyatStat.Events.Domain.Events;

/// <summary>
/// When the event takes place: the moments in UTC and the time zone of the place (ADR-019).
/// </summary>
public sealed record Schedule
{
    Schedule(DateTimeOffset startsAt, DateTimeOffset endsAt, string timeZoneId)
    {
        StartsAt = startsAt;
        EndsAt = endsAt;
        TimeZoneId = timeZoneId;
    }

    public DateTimeOffset StartsAt { get; }

    public DateTimeOffset EndsAt { get; }

    /// <summary>IANA id, for example <c>Europe/Moscow</c>.</summary>
    public string TimeZoneId { get; }

    /// <summary>Creates a schedule from the date and time as they look at the place of the event.</summary>
    /// <param name="localStart">The start without an offset (<see cref="DateTimeKind.Unspecified"/>).</param>
    /// <param name="localEnd">The end without an offset (<see cref="DateTimeKind.Unspecified"/>).</param>
    /// <param name="timeZoneId">The IANA id of the time zone.</param>
    /// <returns>The schedule, or every validation error found.</returns>
    public static ErrorOr<Schedule> Create(DateTime localStart, DateTime localEnd, string timeZoneId)
    {
        // Windows ids are found too, but browsers do not know them.
        if (!TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out var timeZone) || !timeZone.HasIanaId)
        {
            return ScheduleErrors.TimeZoneUnknown;
        }

        var startsAt = ToUtc(localStart, timeZone);
        var endsAt = ToUtc(localEnd, timeZone);

        List<Error> errors = [];
        if (startsAt is null)
        {
            errors.Add(ScheduleErrors.StartsAtInvalid);
        }

        if (endsAt is null)
        {
            errors.Add(ScheduleErrors.EndsAtInvalid);
        }

        if (endsAt <= startsAt)
        {
            errors.Add(ScheduleErrors.EndsBeforeStart);
        }

        return errors.Count > 0 ? errors : new Schedule(startsAt!.Value, endsAt!.Value, timeZone.Id);
    }

    // Null if there is no such local time: it has its own offset, is skipped when the clocks go forward, or its UTC
    // moment is outside the range of DateTimeOffset.
    static DateTimeOffset? ToUtc(DateTime local, TimeZoneInfo timeZone)
    {
        if (local.Kind != DateTimeKind.Unspecified || timeZone.IsInvalidTime(local))
        {
            return null;
        }

        // When the clocks go back the local time happens twice; the larger offset is the earlier moment.
        var offset = timeZone.IsAmbiguousTime(local)
            ? timeZone.GetAmbiguousTimeOffsets(local).Max()
            : timeZone.GetUtcOffset(local);

        var ticks = local.Ticks - offset.Ticks;

        return ticks >= DateTimeOffset.MinValue.Ticks && ticks <= DateTimeOffset.MaxValue.Ticks
            ? new DateTimeOffset(ticks, TimeSpan.Zero)
            : null;
    }
}
