using ErrorOr;
using VyatStat.Kernel.Domain;

namespace VyatStat.Events.Domain.Events;

/// <summary>
/// An event of the group: the root of the aggregate with its members and roles.
/// </summary>
/// <remarks>
/// Methods called by a user take the user's id and check their permissions here, so a command handler cannot forget
/// to. Before anything else they apply the transitions that are already due (ADR-009).
/// </remarks>
public sealed class Event : AggregateRoot, ISoftDeletable
{
    readonly List<EventRole> _roles = [];
    readonly List<EventActor> _actors = [];

    Event(
        string name,
        string description,
        Schedule schedule,
        EventPrivacy privacy,
        EventRegistrationPolicy registrationPolicy,
        DateTimeOffset createdAt)
        : this(name, description, privacy, registrationPolicy, createdAt)
    {
        Schedule = schedule;
    }

    // For EF Core: it cannot pass a value object to a constructor and sets the schedule afterwards.
    Event(
        string name,
        string description,
        EventPrivacy privacy,
        EventRegistrationPolicy registrationPolicy,
        DateTimeOffset createdAt)
    {
        Name = name;
        Description = description;
        Schedule = null!;
        Privacy = privacy;
        RegistrationPolicy = registrationPolicy;
        CreatedAt = createdAt;
    }

    public string Name { get; private set; }

    /// <summary>Empty if the event has no description.</summary>
    public string Description { get; private set; }

    public Schedule Schedule { get; private set; }

    public EventStatus Status { get; private set; } = EventStatus.Draft;

    public EventPrivacy Privacy { get; private set; }

    public EventRegistrationStatus RegistrationStatus { get; private set; } = EventRegistrationStatus.Closed;

    public EventRegistrationPolicy RegistrationPolicy { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? DeletedAt { get; private set; }

    public IReadOnlyCollection<EventRole> Roles => _roles.AsReadOnly();

    public IReadOnlyCollection<EventActor> Actors => _actors.AsReadOnly();

    /// <summary>
    /// Creates a draft with the built-in roles. The user becomes its first member, the creator and an organizer.
    /// </summary>
    /// <remarks>A draft may start in the past, but then it cannot be published.</remarks>
    public static Event Create(
        Guid creatorUserId,
        string name,
        string description,
        Schedule schedule,
        EventPrivacy privacy,
        EventRegistrationPolicy registrationPolicy,
        DateTimeOffset now)
    {
        var created = new Event(name, description, schedule, privacy, registrationPolicy, now);
        var creator = EventRole.Creator();
        var organizer = EventRole.Organizer();
        created._roles.AddRange([creator, organizer, EventRole.Participant()]);
        created._actors.Add(new EventActor(creatorUserId, [creator, organizer], now));

        return created;
    }

    /// <summary>Returns whether the user may know that the event exists.</summary>
    public bool IsVisibleTo(Guid userId) =>
        DeletedAt is null
        && (FindActor(userId) is not null || (Privacy == EventPrivacy.Public && Status != EventStatus.Draft));

    /// <summary>
    /// Replaces the information about the event. What may differ from the current values depends on the status: in a
    /// draft and a published event everything, in an ongoing one only the description, later nothing.
    /// </summary>
    public ErrorOr<Success> Edit(
        Guid userId,
        string name,
        string description,
        Schedule schedule,
        EventPrivacy privacy,
        EventRegistrationPolicy registrationPolicy,
        DateTimeOffset now)
    {
        ApplyTimeTransitions(now);

        if (Authorize(userId, actor => actor.Can(permissions => permissions.CanEditInfo)) is { } denied)
        {
            return denied;
        }

        if (Status is EventStatus.Completed or EventStatus.Cancelled)
        {
            return EventErrors.ReadOnly;
        }

        var onlyDescriptionDiffers = name == Name
            && schedule == Schedule
            && privacy == Privacy
            && registrationPolicy == RegistrationPolicy;

        if (Status == EventStatus.Ongoing && !onlyDescriptionDiffers)
        {
            return EventErrors.OnlyDescriptionEditable;
        }

        if (Status == EventStatus.Published && schedule.StartsAt <= now)
        {
            return EventErrors.StartsInPast;
        }

        Name = name;
        Description = description;
        Schedule = schedule;
        Privacy = privacy;
        RegistrationPolicy = registrationPolicy;

        return Result.Success;
    }

    /// <summary>Publishes a draft that starts in the future.</summary>
    public ErrorOr<Success> Publish(Guid userId, DateTimeOffset now)
    {
        ApplyTimeTransitions(now);

        if (Authorize(userId, actor => actor.Can(permissions => permissions.CanPublish)) is { } denied)
        {
            return denied;
        }

        if (Status != EventStatus.Draft)
        {
            return EventErrors.NotDraft;
        }

        if (Schedule.StartsAt <= now)
        {
            return EventErrors.StartsInPast;
        }

        Status = EventStatus.Published;

        return Result.Success;
    }

    /// <summary>Cancels a published or ongoing event and closes the registration.</summary>
    public ErrorOr<Success> Cancel(Guid userId, DateTimeOffset now)
    {
        ApplyTimeTransitions(now);

        if (Authorize(userId, actor => actor.Can(permissions => permissions.CanCancel)) is { } denied)
        {
            return denied;
        }

        if (Status is not (EventStatus.Published or EventStatus.Ongoing))
        {
            return EventErrors.NotCancellable;
        }

        Status = EventStatus.Cancelled;
        RegistrationStatus = EventRegistrationStatus.Closed;

        return Result.Success;
    }

    /// <summary>Deletes the event softly. Only the creator can do it, in any status.</summary>
    public ErrorOr<Deleted> Delete(Guid userId, DateTimeOffset now)
    {
        ApplyTimeTransitions(now);

        if (Authorize(userId, actor => actor.IsCreator) is { } denied)
        {
            return denied;
        }

        DeletedAt = now;

        return Result.Deleted;
    }

    /// <summary>Starts a published event whose start has come and closes the registration; otherwise does nothing.</summary>
    public void Start(DateTimeOffset now)
    {
        if (Status == EventStatus.Published && Schedule.StartsAt <= now)
        {
            Status = EventStatus.Ongoing;
            RegistrationStatus = EventRegistrationStatus.Closed;
        }
    }

    /// <summary>Completes an ongoing event whose end has come; otherwise does nothing.</summary>
    public void Complete(DateTimeOffset now)
    {
        if (Status == EventStatus.Ongoing && Schedule.EndsAt <= now)
        {
            Status = EventStatus.Completed;
        }
    }

    /// <summary>Applies every transition that is due by <paramref name="now"/>, both of them if the event is over.</summary>
    public void ApplyTimeTransitions(DateTimeOffset now)
    {
        Start(now);
        Complete(now);
    }

    EventActor? FindActor(Guid userId) =>
        _actors.SingleOrDefault(actor => actor.UserId == userId && actor.DeletedAt is null);

    // Null if the user is allowed to act.
    Error? Authorize(Guid userId, Func<EventActor, bool> isAllowed)
    {
        if (!IsVisibleTo(userId))
        {
            return EventErrors.NotFound;
        }

        return FindActor(userId) is { } actor && isAllowed(actor) ? null : EventErrors.Forbidden;
    }
}
