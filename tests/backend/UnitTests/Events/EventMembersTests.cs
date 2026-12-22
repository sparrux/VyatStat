using VyatStat.Events.Domain.Events;
using static VyatStat.UnitTests.Events.EventBuilder;

namespace VyatStat.UnitTests.Events;

public sealed class EventMembersTests
{
    static readonly DateTimeOffset _later = Before.AddHours(1);

    [Theory]
    [InlineData(EventStatus.Draft)]
    [InlineData(EventStatus.Published)]
    [InlineData(EventStatus.Ongoing)]
    public void UnfinishedEvent_AddingUser_IsParticipantWithoutApplication(EventStatus status)
    {
        // Given
        var item = InStatus(status, EventPrivacy.Private);

        // When
        var actor = item.AddActor(Stranger, Creator, NowFor(status)).Value;

        // Then
        actor.UserId.ShouldBe(Stranger);
        actor.JoinedAt.ShouldBe(NowFor(status));
        actor.Roles.ShouldHaveSingleItem().Role.Kind.ShouldBe(EventRoleKind.Participant);
        item.Actors.ShouldContain(actor);
        item.Registrations.ShouldBeEmpty();
        item.IsVisibleTo(Stranger).ShouldBeTrue();
    }

    [Fact]
    public void PendingApplication_AddingApplicant_ApplicationIsApproved()
    {
        // Given
        var item = Open();
        var registration = item.SubmitRegistration(Stranger, Before).Value;

        // When
        var actor = item.AddActor(Stranger, Creator, _later).Value;

        // Then
        registration.Status.ShouldBe(RegistrationStatus.Approved);
        registration.ResolvedAt.ShouldBe(_later);
        item.Actors.Where(found => found.UserId == Stranger).ShouldHaveSingleItem().ShouldBe(actor);
    }

    [Fact]
    public void CurrentMember_AddingAgain_ReturnsAlreadyMemberError()
    {
        // Given
        var item = Draft();
        AddStranger(item);

        // When, Then
        const string AlreadyMember = "Events.Member.AlreadyMember";
        item.AddActor(Stranger, Creator, Before).FirstError.Code.ShouldBe(AlreadyMember);
        item.AddActor(Creator, Creator, Before).FirstError.Code.ShouldBe(AlreadyMember);
        item.Actors.Count.ShouldBe(2);
    }

    [Theory]
    [InlineData(EventStatus.Draft)]
    [InlineData(EventStatus.Published)]
    [InlineData(EventStatus.Ongoing)]
    public void MemberOfUnfinishedEvent_RemovingOrLeaving_MembershipEnds(EventStatus status)
    {
        // Given
        var now = NowFor(status);
        var removedFrom = InStatus(status, EventPrivacy.Private);
        var removed = AddStranger(removedFrom);
        var leftBy = InStatus(status, EventPrivacy.Private);
        var left = AddStranger(leftBy);

        // When
        removedFrom.RemoveActor(removed.Id, Creator, now).IsError.ShouldBeFalse();
        leftBy.Leave(Stranger, now).IsError.ShouldBeFalse();

        // Then
        removed.DeletedAt.ShouldBe(now);
        left.DeletedAt.ShouldBe(now);
        removedFrom.IsVisibleTo(Stranger).ShouldBeFalse();
        leftBy.IsVisibleTo(Stranger).ShouldBeFalse();
    }

    // The status is still the old one: the background job has not completed the event yet (ADR-009).
    [Fact]
    public void EventThatIsOver_ChangingMembers_ReturnsReadOnlyError()
    {
        // Given
        var item = InStatus(EventStatus.Ongoing);
        var actor = AddStranger(item);

        // When, Then
        ShouldBeReadOnly(item, actor, EndsAt);
        item.Status.ShouldBe(EventStatus.Completed);
    }

    [Fact]
    public void CancelledEvent_ChangingMembers_ReturnsReadOnlyError()
    {
        // Given
        var item = InStatus(EventStatus.Published);
        var actor = AddStranger(item);
        item.Cancel(Creator, Before).IsError.ShouldBeFalse();

        // When, Then
        ShouldBeReadOnly(item, actor, Before);
    }

    [Fact]
    public void Creator_RemovingOrLeaving_ReturnsCreatorCannotLeaveError()
    {
        // Given
        var item = Draft();
        var creator = item.Actors.Single();

        // When, Then
        const string CreatorCannotLeave = "Events.Member.CreatorCannotLeave";
        item.RemoveActor(creator.Id, Creator, Before).FirstError.Code.ShouldBe(CreatorCannotLeave);
        item.Leave(Creator, Before).FirstError.Code.ShouldBe(CreatorCannotLeave);
        creator.DeletedAt.ShouldBeNull();
    }

    [Fact]
    public void Participant_AddingOrRemoving_ReturnsForbidden()
    {
        // Given
        var item = Draft();
        var actor = AddStranger(item);

        // When, Then
        const string Forbidden = "Events.Event.Forbidden";
        item.AddActor(Guid.CreateVersion7(), Stranger, Before).FirstError.Code.ShouldBe(Forbidden);
        item.RemoveActor(actor.Id, Stranger, Before).FirstError.Code.ShouldBe(Forbidden);
        item.Actors.Count.ShouldBe(2);
        actor.DeletedAt.ShouldBeNull();
    }

    [Theory]
    [InlineData(EventPrivacy.Public, "Events.Event.Forbidden")]
    [InlineData(EventPrivacy.Private, "Events.Event.NotFound")]
    public void UserWhoIsNotMember_ChangingMembers_ReturnsError(EventPrivacy privacy, string code)
    {
        // Given
        var item = InStatus(EventStatus.Published, privacy);

        // When, Then
        item.AddActor(Stranger, Stranger, Before).FirstError.Code.ShouldBe(code);
        item.RemoveActor(item.Actors.Single().Id, Stranger, Before).FirstError.Code.ShouldBe(code);
        item.Leave(Stranger, Before).FirstError.Code.ShouldBe(code);
    }

    [Fact]
    public void UnknownOrFormerMember_Removing_ReturnsNotFound()
    {
        // Given
        var item = Draft();
        var former = AddStranger(item);
        item.Leave(Stranger, Before).IsError.ShouldBeFalse();

        // When, Then
        const string NotFound = "Events.Member.NotFound";
        item.RemoveActor(former.Id, Creator, _later).FirstError.Code.ShouldBe(NotFound);
        item.RemoveActor(Guid.CreateVersion7(), Creator, _later).FirstError.Code.ShouldBe(NotFound);
        former.DeletedAt.ShouldBe(Before);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void FormerMember_ComingBack_IsNewMembership(bool applies)
    {
        // Given
        var item = Open();
        var former = AddStranger(item);
        item.RemoveActor(former.Id, Creator, Before).IsError.ShouldBeFalse();

        // When
        if (applies)
        {
            var registration = item.SubmitRegistration(Stranger, _later).Value;
            item.ApproveRegistration(registration.Id, Creator, _later).IsError.ShouldBeFalse();
        }
        else
        {
            item.AddActor(Stranger, Creator, _later).IsError.ShouldBeFalse();
        }

        // Then
        var current = item.Actors.Single(actor => actor.UserId == Stranger && actor.DeletedAt is null);
        current.Id.ShouldNotBe(former.Id);
        current.JoinedAt.ShouldBe(_later);
        former.DeletedAt.ShouldBe(Before);
    }

    static Event Open()
    {
        var item = InStatus(EventStatus.Published);
        item.OpenRegistration(Creator, Before).IsError.ShouldBeFalse();

        return item;
    }

    static EventActor AddStranger(Event item) => item.AddActor(Stranger, Creator, Before).Value;

    static void ShouldBeReadOnly(Event item, EventActor actor, DateTimeOffset now)
    {
        const string ReadOnly = "Events.Event.ReadOnly";
        item.AddActor(Guid.CreateVersion7(), Creator, now).FirstError.Code.ShouldBe(ReadOnly);
        item.RemoveActor(actor.Id, Creator, now).FirstError.Code.ShouldBe(ReadOnly);
        item.Leave(actor.UserId, now).FirstError.Code.ShouldBe(ReadOnly);
        item.Actors.Count.ShouldBe(2);
        actor.DeletedAt.ShouldBeNull();
    }
}
