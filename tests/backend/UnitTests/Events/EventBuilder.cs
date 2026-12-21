using VyatStat.Events.Domain.Events;

namespace VyatStat.UnitTests.Events;

/// <summary>Events for the tests: they last from 15:00 to 17:00 UTC on 2027-01-10.</summary>
static class EventBuilder
{
    public static readonly Guid Creator = Guid.CreateVersion7();
    public static readonly Guid Stranger = Guid.CreateVersion7();

    public static readonly DateTimeOffset Before = new(2027, 1, 1, 12, 0, 0, TimeSpan.Zero);
    public static readonly DateTimeOffset StartsAt = new(2027, 1, 10, 15, 0, 0, TimeSpan.Zero);
    public static readonly DateTimeOffset EndsAt = new(2027, 1, 10, 17, 0, 0, TimeSpan.Zero);

    public static readonly Schedule DefaultSchedule = ScheduleFrom(StartsAt);

    public static Schedule ScheduleFrom(DateTimeOffset startsAt) =>
        Schedule.Create(startsAt.DateTime, startsAt.DateTime.AddHours(2), "UTC").Value;

    public static Event Draft(EventPrivacy privacy = EventPrivacy.Public) => Event.Create(
        Creator, "Hike", "Bring water", DefaultSchedule, privacy, EventRegistrationPolicy.Manual, Before);

    public static Event InStatus(EventStatus status, EventPrivacy privacy = EventPrivacy.Public)
    {
        var item = Draft(privacy);
        if (status == EventStatus.Draft)
        {
            return item;
        }

        item.Publish(Creator, Before).IsError.ShouldBeFalse();
        switch (status)
        {
            case EventStatus.Ongoing:
                item.Start(StartsAt);
                break;
            case EventStatus.Completed:
                item.ApplyTimeTransitions(EndsAt);
                break;
            case EventStatus.Cancelled:
                item.Cancel(Creator, Before).IsError.ShouldBeFalse();
                break;
        }

        item.Status.ShouldBe(status);

        return item;
    }

    /// <summary>A moment when an event in this status keeps it.</summary>
    public static DateTimeOffset NowFor(EventStatus status) => status switch
    {
        EventStatus.Ongoing => StartsAt,
        EventStatus.Completed => EndsAt,
        _ => Before,
    };
}
