using System.Text.Json.Serialization;
using VyatStat.Events.Application.Features.Events;
using VyatStat.Events.Domain.Events;

namespace VyatStat.Events.Api.Endpoints.Events.Requests;

/// <summary>The event form, the same for creating and updating: every field the user may change.</summary>
/// <remarks>
/// The fields without a sensible default are required in the JSON: otherwise a forgotten privacy would make the event
/// public.
/// </remarks>
/// <param name="Name">The name, 3–100 characters.</param>
/// <param name="Description">The description, up to 10,000 characters.</param>
/// <param name="Schedule">When the event takes place.</param>
/// <param name="Privacy">Who can see the event once it is published.</param>
/// <param name="RegistrationPolicy">How applications are approved.</param>
public sealed record EventRequest(
    string Name,
    string? Description,
    [property: JsonRequired] ScheduleRequest Schedule,
    [property: JsonRequired] EventPrivacy Privacy,
    [property: JsonRequired] EventRegistrationPolicy RegistrationPolicy);

/// <summary>The date and time as they look at the place of the event (ADR-019).</summary>
/// <param name="StartsAt">The start without an offset, for example <c>2027-01-10T18:00</c>.</param>
/// <param name="EndsAt">The end without an offset.</param>
/// <param name="TimeZoneId">The IANA time zone of the place, for example <c>Europe/Moscow</c>.</param>
public sealed record ScheduleRequest(
    [property: JsonRequired] DateTime StartsAt,
    [property: JsonRequired] DateTime EndsAt,
    [property: JsonRequired] string TimeZoneId)
{
    internal LocalSchedule ToLocalSchedule() => new(StartsAt, EndsAt, TimeZoneId);
}
