using ErrorOr;
using VyatStat.Events.Domain.Events;

namespace VyatStat.Events.Application.Features.Events;

/// <summary>The schedule as the user typed it: the date and time at the place of the event (ADR-019).</summary>
/// <param name="StartsAt">The start without an offset.</param>
/// <param name="EndsAt">The end without an offset.</param>
/// <param name="TimeZoneId">The IANA time zone of the place, for example <c>Europe/Moscow</c>.</param>
public sealed record LocalSchedule(DateTime StartsAt, DateTime EndsAt, string TimeZoneId)
{
    // JSON may carry a null time zone in spite of the type; an empty id is an unknown time zone too.
    internal ErrorOr<Schedule> ToSchedule() => Schedule.Create(StartsAt, EndsAt, TimeZoneId ?? string.Empty);
}
