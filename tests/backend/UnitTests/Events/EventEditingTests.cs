using ErrorOr;
using VyatStat.Events.Domain.Events;
using static VyatStat.UnitTests.Events.EventBuilder;

namespace VyatStat.UnitTests.Events;

public sealed class EventEditingTests
{
    [Theory]
    [InlineData(EventStatus.Draft)]
    [InlineData(EventStatus.Published)]
    public void DraftOrPublishedEvent_EditingEverything_EverythingChanges(EventStatus status)
    {
        // Given
        var item = InStatus(status);
        var schedule = ScheduleFrom(StartsAt.AddDays(1));

        // When
        var result = item.Edit(
            Creator, "Run", "", schedule, EventPrivacy.Private, EventRegistrationPolicy.Auto, Before);

        // Then
        result.IsError.ShouldBeFalse();
        item.Name.ShouldBe("Run");
        item.Description.ShouldBeEmpty();
        item.Schedule.ShouldBe(schedule);
        item.Privacy.ShouldBe(EventPrivacy.Private);
        item.RegistrationPolicy.ShouldBe(EventRegistrationPolicy.Auto);
        item.Status.ShouldBe(status);
    }

    [Fact]
    public void Draft_MovingStartToPast_StartChanges()
    {
        // Given
        var item = Draft();
        var schedule = ScheduleFrom(Before.AddDays(-1));

        // When
        var result = Edit(item, Before, schedule: schedule);

        // Then
        result.IsError.ShouldBeFalse();
        item.Schedule.ShouldBe(schedule);
    }

    [Fact]
    public void PublishedEvent_MovingStartToNow_ReturnsStartsInPastErrorAndChangesNothing()
    {
        // Given
        var item = InStatus(EventStatus.Published);

        // When
        var result = Edit(item, Before, name: "Run", schedule: ScheduleFrom(Before));

        // Then
        result.FirstError.Code.ShouldBe("Events.Event.StartsInPast");
        item.Name.ShouldBe("Hike");
        item.Schedule.ShouldBe(DefaultSchedule);
    }

    [Fact]
    public void OngoingEvent_EditingDescription_DescriptionChanges()
    {
        // Given
        var item = InStatus(EventStatus.Ongoing);

        // When
        var result = Edit(item, StartsAt, description: "Meet at the gate");

        // Then
        result.IsError.ShouldBeFalse();
        item.Description.ShouldBe("Meet at the gate");
    }

    public static TheoryData<string, Schedule, EventPrivacy, EventRegistrationPolicy> NotOnlyDescription => new()
    {
        { "Run", DefaultSchedule, EventPrivacy.Public, EventRegistrationPolicy.Manual },
        { "Hike", ScheduleFrom(StartsAt.AddDays(1)), EventPrivacy.Public, EventRegistrationPolicy.Manual },
        { "Hike", DefaultSchedule, EventPrivacy.Private, EventRegistrationPolicy.Manual },
        { "Hike", DefaultSchedule, EventPrivacy.Public, EventRegistrationPolicy.Auto },
    };

    [Theory]
    [MemberData(nameof(NotOnlyDescription), DisableDiscoveryEnumeration = true)]
    public void OngoingEvent_EditingMoreThanDescription_ReturnsErrorAndChangesNothing(
        string name, Schedule schedule, EventPrivacy privacy, EventRegistrationPolicy policy)
    {
        // Given
        var item = InStatus(EventStatus.Ongoing);

        // When
        var result = item.Edit(Creator, name, "New", schedule, privacy, policy, StartsAt);

        // Then
        result.FirstError.Code.ShouldBe("Events.Event.OnlyDescriptionEditable");
        item.Description.ShouldBe("Bring water");
    }

    [Theory]
    [InlineData(EventStatus.Completed)]
    [InlineData(EventStatus.Cancelled)]
    public void CompletedOrCancelledEvent_EditingDescription_ReturnsReadOnlyError(EventStatus status)
    {
        // Given
        var item = InStatus(status);

        // When
        var result = Edit(item, NowFor(status), description: "New");

        // Then
        result.FirstError.Code.ShouldBe("Events.Event.ReadOnly");
        item.Description.ShouldBe("Bring water");
    }

    static ErrorOr<Success> Edit(
        Event item,
        DateTimeOffset now,
        string? name = null,
        string? description = null,
        Schedule? schedule = null) =>
        item.Edit(
            Creator,
            name ?? item.Name,
            description ?? item.Description,
            schedule ?? item.Schedule,
            item.Privacy,
            item.RegistrationPolicy,
            now);
}
