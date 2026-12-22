using VyatStat.Events.Domain.Events;
using static VyatStat.UnitTests.Events.EventBuilder;

namespace VyatStat.UnitTests.Events;

public sealed class EventAccessTests
{
    [Theory]
    [InlineData(EventStatus.Draft, EventPrivacy.Public, false)]
    [InlineData(EventStatus.Published, EventPrivacy.Public, true)]
    [InlineData(EventStatus.Cancelled, EventPrivacy.Public, true)]
    [InlineData(EventStatus.Published, EventPrivacy.Private, false)]
    public void Event_CheckingVisibility_StrangerSeesOnlyPublicEventsThatAreNotDrafts(
        EventStatus status, EventPrivacy privacy, bool visibleToStranger)
    {
        // Given
        var item = InStatus(status, privacy);

        // When, Then
        item.IsVisibleTo(Stranger).ShouldBe(visibleToStranger);
        item.IsVisibleTo(Creator).ShouldBeTrue();
    }

    [Fact]
    public void PublicEvent_ChangingByStranger_ReturnsForbiddenAndChangesNothing()
    {
        // Given
        var item = InStatus(EventStatus.Published);

        // When, Then
        ShouldRejectEveryAction(item, "Events.Event.Forbidden");
        item.Status.ShouldBe(EventStatus.Published);
        item.DeletedAt.ShouldBeNull();
    }

    [Theory]
    [InlineData(EventStatus.Draft, EventPrivacy.Public)]
    [InlineData(EventStatus.Published, EventPrivacy.Private)]
    public void HiddenEvent_ChangingByStranger_ReturnsNotFound(EventStatus status, EventPrivacy privacy)
    {
        // Given
        var item = InStatus(status, privacy);

        // When, Then
        ShouldRejectEveryAction(item, "Events.Event.NotFound");
    }

    static void ShouldRejectEveryAction(Event item, string code)
    {
        item.Publish(Stranger, Before).FirstError.Code.ShouldBe(code);
        item.Cancel(Stranger, Before).FirstError.Code.ShouldBe(code);
        item.Delete(Stranger, Before).FirstError.Code.ShouldBe(code);
        item.Edit(Stranger, "Run", "", DefaultSchedule, item.Privacy, item.RegistrationPolicy, Before)
            .FirstError.Code.ShouldBe(code);
        item.OpenRegistration(Stranger, Before).FirstError.Code.ShouldBe(code);
        item.CloseRegistration(Stranger, Before).FirstError.Code.ShouldBe(code);
        item.ApproveRegistration(Guid.CreateVersion7(), Stranger, Before).FirstError.Code.ShouldBe(code);
        item.RejectRegistration(Guid.CreateVersion7(), Stranger, Before).FirstError.Code.ShouldBe(code);
    }
}
