using ErrorOr;
using VyatStat.Kernel.Domain;

namespace VyatStat.Events.Domain.Events;

/// <summary>
/// An event of the group: the root of the aggregate with its members, roles and applications.
/// </summary>
/// <remarks>
/// Methods called by a user take the user's id and check their permissions here, so a command handler cannot forget
/// to. Before anything else they apply the transitions that are already due (ADR-009).
/// </remarks>
public sealed class Event : AggregateRoot, ISoftDeletable
{
    readonly List<EventRole> _roles = [];
    readonly List<EventActor> _actors = [];
    readonly List<Registration> _registrations = [];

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

    /// <summary>All applications, the resolved ones too. A user has at most one pending application.</summary>
    public IReadOnlyCollection<Registration> Registrations => _registrations.AsReadOnly();

    EventRole ParticipantRole => _roles.Single(role => role.Kind == EventRoleKind.Participant);

    bool IsReadOnly => Status is EventStatus.Completed or EventStatus.Cancelled;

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

    /// <summary>
    /// Returns whether the user may know that the event exists. An applicant sees an event that has become private
    /// while the application is pending.
    /// </summary>
    public bool IsVisibleTo(Guid userId) =>
        DeletedAt is null
        && (FindActor(userId) is not null
            || FindPendingRegistration(userId) is not null
            || (Privacy == EventPrivacy.Public && Status != EventStatus.Draft));

    /// <summary>
    /// Replaces the information about the event. What may differ from the current values depends on the status: in a
    /// draft and a published event everything, in an ongoing one only the description, later nothing.
    /// </summary>
    /// <remarks>
    /// A new registration policy is for new applications only: the pending ones still wait for a decision.
    /// </remarks>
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

        if (IsReadOnly)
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

    /// <summary>
    /// Cancels a published or ongoing event, closes the registration and rejects the pending applications.
    /// </summary>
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
        EndRegistration(RejectionReason.EventCancelled, now);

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

    /// <summary>Opens the registration of a published event; does nothing if it is already open.</summary>
    public ErrorOr<Success> OpenRegistration(Guid userId, DateTimeOffset now)
    {
        ApplyTimeTransitions(now);

        if (Authorize(userId, actor => actor.Can(permissions => permissions.CanChangeRegistrationStatus)) is { } denied)
        {
            return denied;
        }

        if (Status != EventStatus.Published)
        {
            return EventErrors.NotPublished;
        }

        RegistrationStatus = EventRegistrationStatus.Open;

        return Result.Success;
    }

    /// <summary>
    /// Stops accepting new applications; does nothing if the registration is already closed. The pending applications
    /// still wait for a decision.
    /// </summary>
    public ErrorOr<Success> CloseRegistration(Guid userId, DateTimeOffset now)
    {
        ApplyTimeTransitions(now);

        if (Authorize(userId, actor => actor.Can(permissions => permissions.CanChangeRegistrationStatus)) is { } denied)
        {
            return denied;
        }

        RegistrationStatus = EventRegistrationStatus.Closed;

        return Result.Success;
    }

    /// <summary>
    /// Submits an application of the user. With <see cref="EventRegistrationPolicy.Auto"/> it is approved at once.
    /// </summary>
    public ErrorOr<Registration> SubmitRegistration(Guid userId, DateTimeOffset now)
    {
        ApplyTimeTransitions(now);

        if (!IsVisibleTo(userId))
        {
            return EventErrors.NotFound;
        }

        if (FindActor(userId) is not null)
        {
            return RegistrationErrors.AlreadyMember;
        }

        if (FindPendingRegistration(userId) is not null)
        {
            return RegistrationErrors.AlreadyPending;
        }

        // It is open only while the event is published.
        if (RegistrationStatus != EventRegistrationStatus.Open)
        {
            return RegistrationErrors.Closed;
        }

        var registration = new Registration(userId, now);
        _registrations.Add(registration);

        if (RegistrationPolicy == EventRegistrationPolicy.Auto)
        {
            Admit(registration, now);
        }

        return registration;
    }

    /// <summary>Withdraws a pending application. Only its author can do it, also when the registration is closed.</summary>
    public ErrorOr<Success> CancelRegistration(Guid registrationId, Guid userId, DateTimeOffset now)
    {
        ApplyTimeTransitions(now);

        if (!IsVisibleTo(userId))
        {
            return EventErrors.NotFound;
        }

        var registration = FindRegistration(registrationId);
        if (registration is null || registration.UserId != userId)
        {
            return RegistrationErrors.NotFound;
        }

        if (!registration.IsPending)
        {
            return RegistrationErrors.NotPending;
        }

        registration.Cancel(now);

        return Result.Success;
    }

    /// <summary>
    /// Approves a pending application, also when the registration is closed: the applicant becomes a participant.
    /// </summary>
    public ErrorOr<Success> ApproveRegistration(Guid registrationId, Guid userId, DateTimeOffset now) =>
        Decide(registrationId, userId, now, registration => Admit(registration, now));

    /// <summary>Rejects a pending application, also when the registration is closed.</summary>
    public ErrorOr<Success> RejectRegistration(Guid registrationId, Guid userId, DateTimeOffset now) =>
        Decide(registrationId, userId, now, registration => registration.Reject(RejectionReason.ByOrganizer, now));

    /// <summary>
    /// Adds a user as a participant without an application. A pending application of the user is approved.
    /// </summary>
    /// <param name="newUserId">The user to add. The caller checks that the user exists.</param>
    /// <param name="userId">The user who adds.</param>
    /// <param name="now">The current time.</param>
    public ErrorOr<EventActor> AddActor(Guid newUserId, Guid userId, DateTimeOffset now)
    {
        ApplyTimeTransitions(now);

        if (Authorize(userId, actor => actor.Can(permissions => permissions.CanAddActors)) is { } denied)
        {
            return denied;
        }

        if (IsReadOnly)
        {
            return EventErrors.ReadOnly;
        }

        if (FindActor(newUserId) is not null)
        {
            return MemberErrors.AlreadyMember;
        }

        return FindPendingRegistration(newUserId) is { } registration
            ? Admit(registration, now)
            : AddParticipant(newUserId, now);
    }

    /// <summary>Removes any member except the creator. The user may apply again.</summary>
    public ErrorOr<Deleted> RemoveActor(Guid actorId, Guid userId, DateTimeOffset now)
    {
        ApplyTimeTransitions(now);

        if (Authorize(userId, actor => actor.Can(permissions => permissions.CanRemoveActors)) is { } denied)
        {
            return denied;
        }

        return EndMembership(_actors.SingleOrDefault(actor => actor.Id == actorId && actor.DeletedAt is null), now);
    }

    /// <summary>Ends the membership of the user. The creator can only delete the event.</summary>
    public ErrorOr<Deleted> Leave(Guid userId, DateTimeOffset now)
    {
        ApplyTimeTransitions(now);

        if (Authorize(userId, _ => true) is { } denied)
        {
            return denied;
        }

        return EndMembership(FindActor(userId), now);
    }

    /// <summary>
    /// Creates a custom role. The user can give it only the rights they have, or the right to manage roles would give
    /// every other one.
    /// </summary>
    /// <remarks>The name is unique among the current roles, ignoring case.</remarks>
    public ErrorOr<EventRole> CreateRole(string name, EventPermissions permissions, Guid userId, DateTimeOffset now)
    {
        var authorized = AuthorizeRoleChange(userId, granted => granted.CanManageRoles, now);
        if (authorized.IsError)
        {
            return authorized.Errors;
        }

        name = name.Trim();
        if (IsRoleNameTaken(name))
        {
            return RoleErrors.NameTaken;
        }

        if (!authorized.Value.CanChange(EventPermissions.None, permissions))
        {
            return RoleErrors.BeyondOwnPermissions;
        }

        var role = EventRole.Custom(name, permissions);
        _roles.Add(role);

        return role;
    }

    /// <summary>
    /// Replaces the name and the rights of a role; the user can switch only the rights they have. A built-in role
    /// keeps its name, and the creator role cannot be changed at all.
    /// </summary>
    public ErrorOr<Success> EditRole(
        Guid roleId,
        string name,
        EventPermissions permissions,
        Guid userId,
        DateTimeOffset now)
    {
        var authorized = AuthorizeRoleChange(userId, granted => granted.CanManageRoles, now);
        if (authorized.IsError)
        {
            return authorized.Errors;
        }

        if (FindRole(roleId) is not { } role)
        {
            return RoleErrors.NotFound;
        }

        if (role.Kind == EventRoleKind.Creator)
        {
            return RoleErrors.CreatorFixed;
        }

        name = name.Trim();
        if (role.Kind != EventRoleKind.Custom && name != role.Name)
        {
            return RoleErrors.BuiltIn;
        }

        if (IsRoleNameTaken(name, except: role))
        {
            return RoleErrors.NameTaken;
        }

        if (!authorized.Value.CanChange(role.Permissions, permissions))
        {
            return RoleErrors.BeyondOwnPermissions;
        }

        role.Edit(name, permissions);

        return Result.Success;
    }

    /// <summary>
    /// Deletes a custom role softly. The members who had no other role become participants.
    /// </summary>
    public ErrorOr<Deleted> DeleteRole(Guid roleId, Guid userId, DateTimeOffset now)
    {
        var authorized = AuthorizeRoleChange(userId, granted => granted.CanManageRoles, now);
        if (authorized.IsError)
        {
            return authorized.Errors;
        }

        if (FindRole(roleId) is not { } role)
        {
            return RoleErrors.NotFound;
        }

        if (role.Kind != EventRoleKind.Custom)
        {
            return RoleErrors.BuiltIn;
        }

        if (!authorized.Value.CanChange(role.Permissions, EventPermissions.None))
        {
            return RoleErrors.BeyondOwnPermissions;
        }

        role.Delete(now);
        foreach (var actor in _actors.Where(actor => actor.DeletedAt is null && actor.Roles.Count == 0))
        {
            actor.SetRoles([ParticipantRole]);
        }

        return Result.Deleted;
    }

    /// <summary>
    /// Replaces the roles of a member. The user can give and take away only the roles whose rights they all have;
    /// nobody can give or take away the creator role.
    /// </summary>
    /// <param name="actorId">The member, maybe the user themselves.</param>
    /// <param name="roleIds">All roles the member must have, at least one.</param>
    /// <param name="userId">The user who assigns.</param>
    /// <param name="now">The current time.</param>
    public ErrorOr<Success> AssignRoles(
        Guid actorId,
        IReadOnlyCollection<Guid> roleIds,
        Guid userId,
        DateTimeOffset now)
    {
        var authorized = AuthorizeRoleChange(userId, granted => granted.CanAssignRoles, now);
        if (authorized.IsError)
        {
            return authorized.Errors;
        }

        if (roleIds.Count == 0)
        {
            return MemberErrors.RolesRequired;
        }

        if (_actors.SingleOrDefault(found => found.Id == actorId && found.DeletedAt is null) is not { } actor)
        {
            return MemberErrors.NotFound;
        }

        var roles = new HashSet<EventRole>();
        foreach (var roleId in roleIds)
        {
            if (FindRole(roleId) is not { } role)
            {
                return RoleErrors.NotFound;
            }

            roles.Add(role);
        }

        var changed = roles.ToHashSet();
        changed.SymmetricExceptWith(actor.Roles.Select(assigned => assigned.Role));

        if (changed.Any(role => role.Kind == EventRoleKind.Creator))
        {
            return RoleErrors.CreatorFixed;
        }

        if (!changed.All(role => authorized.Value.CanChange(EventPermissions.None, role.Permissions)))
        {
            return RoleErrors.BeyondOwnPermissions;
        }

        actor.SetRoles(roles);

        return Result.Success;
    }

    /// <summary>
    /// Starts a published event whose start has come, closes the registration and rejects the pending applications;
    /// otherwise does nothing.
    /// </summary>
    public void Start(DateTimeOffset now)
    {
        if (Status == EventStatus.Published && Schedule.StartsAt <= now)
        {
            Status = EventStatus.Ongoing;
            EndRegistration(RejectionReason.EventStarted, now);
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

    ErrorOr<Success> Decide(Guid registrationId, Guid userId, DateTimeOffset now, Action<Registration> decision)
    {
        ApplyTimeTransitions(now);

        if (Authorize(userId, actor => actor.Can(permissions => permissions.CanManageRegistrations)) is { } denied)
        {
            return denied;
        }

        if (FindRegistration(registrationId) is not { } registration)
        {
            return RegistrationErrors.NotFound;
        }

        if (!registration.IsPending)
        {
            return RegistrationErrors.NotPending;
        }

        decision(registration);

        return Result.Success;
    }

    EventActor Admit(Registration registration, DateTimeOffset now)
    {
        registration.Approve(now);

        return AddParticipant(registration.UserId, now);
    }

    EventActor AddParticipant(Guid userId, DateTimeOffset now)
    {
        var actor = new EventActor(userId, [ParticipantRole], now);
        _actors.Add(actor);

        return actor;
    }

    ErrorOr<Deleted> EndMembership(EventActor? actor, DateTimeOffset now)
    {
        // The members of a finished event are its history.
        if (IsReadOnly)
        {
            return EventErrors.ReadOnly;
        }

        if (actor is null)
        {
            return MemberErrors.NotFound;
        }

        if (actor.IsCreator)
        {
            return MemberErrors.CreatorCannotLeave;
        }

        actor.Delete(now);

        return Result.Deleted;
    }

    void EndRegistration(RejectionReason reason, DateTimeOffset now)
    {
        RegistrationStatus = EventRegistrationStatus.Closed;
        foreach (var registration in _registrations.Where(registration => registration.IsPending))
        {
            registration.Reject(reason, now);
        }
    }

    // What every change of the roles starts with. Returns the member who makes it.
    ErrorOr<EventActor> AuthorizeRoleChange(Guid userId, Func<EventPermissions, bool> permission, DateTimeOffset now)
    {
        ApplyTimeTransitions(now);

        if (Authorize(userId, actor => actor.Can(permission)) is { } denied)
        {
            return denied;
        }

        return IsReadOnly ? EventErrors.ReadOnly : FindActor(userId)!;
    }

    bool IsRoleNameTaken(string name, EventRole? except = null) =>
        _roles.Any(role => role != except
            && role.DeletedAt is null
            && role.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

    EventRole? FindRole(Guid roleId) =>
        _roles.SingleOrDefault(role => role.Id == roleId && role.DeletedAt is null);

    EventActor? FindActor(Guid userId) =>
        _actors.SingleOrDefault(actor => actor.UserId == userId && actor.DeletedAt is null);

    Registration? FindRegistration(Guid registrationId) =>
        _registrations.SingleOrDefault(registration => registration.Id == registrationId);

    Registration? FindPendingRegistration(Guid userId) =>
        _registrations.SingleOrDefault(registration => registration.UserId == userId && registration.IsPending);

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
