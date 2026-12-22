using VyatStat.Events.Domain.Events;
using static VyatStat.UnitTests.Events.EventBuilder;

namespace VyatStat.UnitTests.Events;

public sealed class EventRegistrationTests
{
    static readonly DateTimeOffset _later = Before.AddHours(1);

    [Fact]
    public void PublishedEvent_OpeningAndClosingRegistration_StatusFollowsAndRepeatingChangesNothing()
    {
        // Given
        var item = InStatus(EventStatus.Published);

        // When, Then
        foreach (var _ in Enumerable.Range(0, 2))
        {
            item.OpenRegistration(Creator, Before).IsError.ShouldBeFalse();
            item.OpenRegistration(Creator, Before).IsError.ShouldBeFalse();
            item.RegistrationStatus.ShouldBe(EventRegistrationStatus.Open);

            item.CloseRegistration(Creator, Before).IsError.ShouldBeFalse();
            item.CloseRegistration(Creator, Before).IsError.ShouldBeFalse();
            item.RegistrationStatus.ShouldBe(EventRegistrationStatus.Closed);
        }
    }

    [Theory]
    [InlineData(EventStatus.Draft)]
    [InlineData(EventStatus.Ongoing)]
    [InlineData(EventStatus.Completed)]
    [InlineData(EventStatus.Cancelled)]
    public void EventThatIsNotPublished_OpeningRegistration_ReturnsNotPublishedError(EventStatus status)
    {
        // Given
        var item = InStatus(status);

        // When
        var result = item.OpenRegistration(Creator, NowFor(status));

        // Then
        result.FirstError.Code.ShouldBe("Events.Event.NotPublished");
        item.RegistrationStatus.ShouldBe(EventRegistrationStatus.Closed);
    }

    [Fact]
    public void ManualPolicy_SubmittingApplication_IsPendingAndUserIsNotMember()
    {
        // Given
        var item = Open();

        // When
        var registration = item.SubmitRegistration(Stranger, _later).Value;

        // Then
        item.Registrations.ShouldHaveSingleItem().ShouldBe(registration);
        registration.UserId.ShouldBe(Stranger);
        registration.Status.ShouldBe(RegistrationStatus.Pending);
        registration.CreatedAt.ShouldBe(_later);
        registration.ResolvedAt.ShouldBeNull();
        IsMember(item).ShouldBeFalse();
    }

    [Fact]
    public void AutoPolicy_SubmittingApplication_IsApprovedAndUserIsParticipant()
    {
        // Given
        var item = Open();
        SetPolicy(item, EventRegistrationPolicy.Auto);

        // When
        var registration = item.SubmitRegistration(Stranger, _later).Value;

        // Then
        registration.Status.ShouldBe(RegistrationStatus.Approved);
        registration.ResolvedAt.ShouldBe(_later);
        ShouldBeParticipant(item, _later);
    }

    [Fact]
    public void PendingApplication_ChangingPolicyToAuto_StaysPending()
    {
        // Given
        var item = Open();
        var registration = item.SubmitRegistration(Stranger, Before).Value;

        // When
        SetPolicy(item, EventRegistrationPolicy.Auto);

        // Then
        registration.Status.ShouldBe(RegistrationStatus.Pending);
        IsMember(item).ShouldBeFalse();
    }

    [Fact]
    public void ClosedRegistration_SubmittingApplication_ReturnsClosedError()
    {
        // Given
        var item = InStatus(EventStatus.Published);

        // When
        var result = item.SubmitRegistration(Stranger, Before);

        // Then
        result.FirstError.Code.ShouldBe("Events.Registration.Closed");
        item.Registrations.ShouldBeEmpty();
    }

    // The background job has not run yet, but the event has already started (ADR-009).
    [Fact]
    public void OpenRegistrationOfStartedEvent_SubmittingApplication_ReturnsClosedError()
    {
        // Given
        var item = Open();

        // When
        var result = item.SubmitRegistration(Stranger, StartsAt);

        // Then
        result.FirstError.Code.ShouldBe("Events.Registration.Closed");
    }

    [Fact]
    public void PrivateEvent_SubmittingApplicationByStranger_ReturnsNotFound()
    {
        // Given
        var item = Open(EventPrivacy.Private);

        // When
        var result = item.SubmitRegistration(Stranger, Before);

        // Then
        result.FirstError.Code.ShouldBe("Events.Event.NotFound");
    }

    [Fact]
    public void MemberOrPendingApplicant_SubmittingApplication_ReturnsError()
    {
        // Given
        var item = Open();
        item.SubmitRegistration(Stranger, Before).IsError.ShouldBeFalse();

        // When, Then
        item.SubmitRegistration(Creator, Before).FirstError.Code.ShouldBe("Events.Registration.AlreadyMember");
        item.SubmitRegistration(Stranger, Before).FirstError.Code.ShouldBe("Events.Registration.AlreadyPending");
        item.Registrations.Count.ShouldBe(1);
    }

    [Theory]
    [InlineData(RegistrationStatus.Rejected)]
    [InlineData(RegistrationStatus.Cancelled)]
    public void ResolvedApplication_SubmittingAgain_NewOneIsPendingAndOldOneKept(RegistrationStatus status)
    {
        // Given
        var item = Open();
        var first = item.SubmitRegistration(Stranger, Before).Value;
        Resolve(item, first, status);

        // When
        var second = item.SubmitRegistration(Stranger, _later).Value;

        // Then
        second.Id.ShouldNotBe(first.Id);
        second.Status.ShouldBe(RegistrationStatus.Pending);
        first.Status.ShouldBe(status);
        item.Registrations.Count.ShouldBe(2);
    }

    // Closing the registration only stops new applications.
    [Theory]
    [InlineData(RegistrationStatus.Approved, null)]
    [InlineData(RegistrationStatus.Rejected, RejectionReason.ByOrganizer)]
    [InlineData(RegistrationStatus.Cancelled, null)]
    public void PendingApplicationAndClosedRegistration_Resolving_IsResolvedOnce(
        RegistrationStatus status, RejectionReason? reason)
    {
        // Given
        var item = Open();
        var registration = item.SubmitRegistration(Stranger, Before).Value;
        item.CloseRegistration(Creator, Before).IsError.ShouldBeFalse();
        registration.Status.ShouldBe(RegistrationStatus.Pending);

        // When
        Resolve(item, registration, status);

        // Then
        registration.Status.ShouldBe(status);
        registration.ResolvedAt.ShouldBe(_later);
        registration.RejectionReason.ShouldBe(reason);
        IsMember(item).ShouldBe(status == RegistrationStatus.Approved);

        const string NotPending = "Events.Registration.NotPending";
        item.ApproveRegistration(registration.Id, Creator, _later).FirstError.Code.ShouldBe(NotPending);
        item.RejectRegistration(registration.Id, Creator, _later).FirstError.Code.ShouldBe(NotPending);
        item.CancelRegistration(registration.Id, Stranger, _later).FirstError.Code.ShouldBe(NotPending);
        registration.Status.ShouldBe(status);
    }

    [Fact]
    public void ApprovedApplication_CheckingMember_HasOnlyParticipantRole()
    {
        // Given
        var item = Open();
        var registration = item.SubmitRegistration(Stranger, Before).Value;

        // When
        item.ApproveRegistration(registration.Id, Creator, _later).IsError.ShouldBeFalse();

        // Then
        ShouldBeParticipant(item, _later);
    }

    [Fact]
    public void PendingApplication_DecidingOrCancellingByWrongUser_ReturnsErrorAndStaysPending()
    {
        // Given
        var item = Open();
        var registration = item.SubmitRegistration(Stranger, Before).Value;

        // When, Then
        item.ApproveRegistration(registration.Id, Stranger, Before).FirstError.Code.ShouldBe("Events.Event.Forbidden");
        item.RejectRegistration(registration.Id, Stranger, Before).FirstError.Code.ShouldBe("Events.Event.Forbidden");
        item.CancelRegistration(registration.Id, Creator, Before)
            .FirstError.Code.ShouldBe("Events.Registration.NotFound");
        registration.Status.ShouldBe(RegistrationStatus.Pending);
    }

    [Fact]
    public void UnknownApplication_Resolving_ReturnsNotFound()
    {
        // Given
        var item = Open();
        var id = Guid.CreateVersion7();

        // When, Then
        const string NotFound = "Events.Registration.NotFound";
        item.ApproveRegistration(id, Creator, Before).FirstError.Code.ShouldBe(NotFound);
        item.RejectRegistration(id, Creator, Before).FirstError.Code.ShouldBe(NotFound);
        item.CancelRegistration(id, Creator, Before).FirstError.Code.ShouldBe(NotFound);
    }

    [Fact]
    public void PendingAndResolvedApplications_StartingEvent_OnlyPendingIsRejected()
    {
        // Given
        var item = Open();
        var cancelled = item.SubmitRegistration(Stranger, Before).Value;
        Resolve(item, cancelled, RegistrationStatus.Cancelled);
        var pending = item.SubmitRegistration(Stranger, _later).Value;

        // When
        item.Start(StartsAt);

        // Then
        item.RegistrationStatus.ShouldBe(EventRegistrationStatus.Closed);
        pending.Status.ShouldBe(RegistrationStatus.Rejected);
        pending.RejectionReason.ShouldBe(RejectionReason.EventStarted);
        pending.ResolvedAt.ShouldBe(StartsAt);
        cancelled.Status.ShouldBe(RegistrationStatus.Cancelled);
    }

    [Fact]
    public void PendingApplication_CancellingEvent_IsRejectedAndRegistrationClosed()
    {
        // Given
        var item = Open();
        var pending = item.SubmitRegistration(Stranger, Before).Value;

        // When
        item.Cancel(Creator, _later).IsError.ShouldBeFalse();

        // Then
        item.RegistrationStatus.ShouldBe(EventRegistrationStatus.Closed);
        pending.Status.ShouldBe(RegistrationStatus.Rejected);
        pending.RejectionReason.ShouldBe(RejectionReason.EventCancelled);
        pending.ResolvedAt.ShouldBe(_later);
    }

    [Theory]
    [InlineData(RegistrationStatus.Approved, true)]
    [InlineData(RegistrationStatus.Rejected, false)]
    [InlineData(RegistrationStatus.Cancelled, false)]
    public void EventMadePrivate_CheckingVisibility_ApplicantSeesItWhilePendingOrMember(
        RegistrationStatus status, bool visible)
    {
        // Given
        var item = Open();
        var registration = item.SubmitRegistration(Stranger, Before).Value;
        item.Edit(
            Creator, item.Name, item.Description, item.Schedule, EventPrivacy.Private, item.RegistrationPolicy, Before)
            .IsError.ShouldBeFalse();
        item.IsVisibleTo(Stranger).ShouldBeTrue();

        // When
        Resolve(item, registration, status);

        // Then
        item.IsVisibleTo(Stranger).ShouldBe(visible);
    }

    static Event Open(EventPrivacy privacy = EventPrivacy.Public)
    {
        var item = InStatus(EventStatus.Published, privacy);
        item.OpenRegistration(Creator, Before).IsError.ShouldBeFalse();

        return item;
    }

    static void SetPolicy(Event item, EventRegistrationPolicy policy) =>
        item.Edit(Creator, item.Name, item.Description, item.Schedule, item.Privacy, policy, Before)
            .IsError.ShouldBeFalse();

    static void Resolve(Event item, Registration registration, RegistrationStatus status)
    {
        var result = status switch
        {
            RegistrationStatus.Approved => item.ApproveRegistration(registration.Id, Creator, _later),
            RegistrationStatus.Rejected => item.RejectRegistration(registration.Id, Creator, _later),
            _ => item.CancelRegistration(registration.Id, Stranger, _later),
        };
        result.IsError.ShouldBeFalse();
    }

    static bool IsMember(Event item) => item.Actors.Any(actor => actor.UserId == Stranger);

    static void ShouldBeParticipant(Event item, DateTimeOffset joinedAt)
    {
        var actor = item.Actors.Single(actor => actor.UserId == Stranger);
        actor.JoinedAt.ShouldBe(joinedAt);
        actor.Roles.ShouldHaveSingleItem().Role.Kind.ShouldBe(EventRoleKind.Participant);
    }
}
