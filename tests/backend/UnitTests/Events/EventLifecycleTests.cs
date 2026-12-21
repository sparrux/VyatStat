using VyatStat.Events.Domain.Events;
using static VyatStat.UnitTests.Events.EventBuilder;

namespace VyatStat.UnitTests.Events;

public sealed class EventLifecycleTests
{
    [Fact]
    public void DraftStartingInFuture_Publishing_EventIsPublished()
    {
        // Given
        var item = Draft();

        // When
        var result = item.Publish(Creator, StartsAt.AddTicks(-1));

        // Then
        result.IsError.ShouldBeFalse();
        item.Status.ShouldBe(EventStatus.Published);
    }

    [Fact]
    public void DraftStartingNow_Publishing_ReturnsStartsInPastError()
    {
        // Given
        var item = Draft();

        // When
        var result = item.Publish(Creator, StartsAt);

        // Then
        result.FirstError.Code.ShouldBe("Events.Event.StartsInPast");
        item.Status.ShouldBe(EventStatus.Draft);
    }

    [Theory]
    [InlineData(EventStatus.Published)]
    [InlineData(EventStatus.Ongoing)]
    [InlineData(EventStatus.Completed)]
    [InlineData(EventStatus.Cancelled)]
    public void EventThatIsNotDraft_Publishing_ReturnsNotDraftError(EventStatus status)
    {
        // Given
        var item = InStatus(status);

        // When
        var result = item.Publish(Creator, NowFor(status));

        // Then
        result.FirstError.Code.ShouldBe("Events.Event.NotDraft");
        item.Status.ShouldBe(status);
    }

    [Theory]
    [InlineData(EventStatus.Published)]
    [InlineData(EventStatus.Ongoing)]
    public void PublishedOrOngoingEvent_Cancelling_EventIsCancelled(EventStatus status)
    {
        // Given
        var item = InStatus(status);

        // When
        var result = item.Cancel(Creator, NowFor(status));

        // Then
        result.IsError.ShouldBeFalse();
        item.Status.ShouldBe(EventStatus.Cancelled);
    }

    [Theory]
    [InlineData(EventStatus.Draft)]
    [InlineData(EventStatus.Completed)]
    [InlineData(EventStatus.Cancelled)]
    public void DraftCompletedOrCancelledEvent_Cancelling_ReturnsNotCancellableError(EventStatus status)
    {
        // Given
        var item = InStatus(status);

        // When
        var result = item.Cancel(Creator, NowFor(status));

        // Then
        result.FirstError.Code.ShouldBe("Events.Event.NotCancellable");
        item.Status.ShouldBe(status);
    }

    [Theory]
    [InlineData(EventStatus.Draft)]
    [InlineData(EventStatus.Published)]
    [InlineData(EventStatus.Ongoing)]
    [InlineData(EventStatus.Completed)]
    [InlineData(EventStatus.Cancelled)]
    public void EventInAnyStatus_DeletingByCreator_EventIsDeletedAndNoLongerVisible(EventStatus status)
    {
        // Given
        var item = InStatus(status);
        var now = NowFor(status);

        // When
        var result = item.Delete(Creator, now);

        // Then
        result.IsError.ShouldBeFalse();
        item.DeletedAt.ShouldBe(now);
        item.IsVisibleTo(Creator).ShouldBeFalse();
        item.Delete(Creator, now).FirstError.Code.ShouldBe("Events.Event.NotFound");
    }

    [Fact]
    public void PublishedEvent_ReachingStartAndEnd_StatusFollowsTime()
    {
        // Given
        var item = InStatus(EventStatus.Published);

        // When, Then
        item.ApplyTimeTransitions(StartsAt.AddTicks(-1));
        item.Status.ShouldBe(EventStatus.Published);

        item.ApplyTimeTransitions(StartsAt);
        item.Status.ShouldBe(EventStatus.Ongoing);

        item.ApplyTimeTransitions(EndsAt.AddTicks(-1));
        item.Status.ShouldBe(EventStatus.Ongoing);

        item.ApplyTimeTransitions(EndsAt);
        item.Status.ShouldBe(EventStatus.Completed);
    }

    [Theory]
    [InlineData(EventStatus.Draft)]
    [InlineData(EventStatus.Cancelled)]
    public void DraftOrCancelledEvent_ReachingEnd_StatusStays(EventStatus status)
    {
        // Given
        var item = InStatus(status);

        // When
        item.ApplyTimeTransitions(EndsAt);

        // Then
        item.Status.ShouldBe(status);
    }

    // The background job has not run yet, but the event is already over (ADR-009).
    [Fact]
    public void PublishedEventThatIsOver_Cancelling_IsCompletedFirstAndReturnsError()
    {
        // Given
        var item = InStatus(EventStatus.Published);

        // When
        var result = item.Cancel(Creator, EndsAt);

        // Then
        result.FirstError.Code.ShouldBe("Events.Event.NotCancellable");
        item.Status.ShouldBe(EventStatus.Completed);
    }
}
