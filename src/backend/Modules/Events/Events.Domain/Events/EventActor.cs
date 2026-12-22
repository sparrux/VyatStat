using VyatStat.Kernel.Domain;

namespace VyatStat.Events.Domain.Events;

/// <summary>A member of the event. A member always has at least one role.</summary>
public sealed class EventActor : Entity, ISoftDeletable
{
    readonly List<EventActorRole> _roles = [];

    internal EventActor(Guid userId, IEnumerable<EventRole> roles, DateTimeOffset joinedAt)
        : this(userId, joinedAt)
    {
        _roles.AddRange(roles.Select(role => new EventActorRole(Id, role)));
    }

    // For EF Core: it loads the roles afterwards.
    EventActor(Guid userId, DateTimeOffset joinedAt)
    {
        UserId = userId;
        JoinedAt = joinedAt;
    }

    /// <summary>The user from the Identity module.</summary>
    public Guid UserId { get; private set; }

    public DateTimeOffset JoinedAt { get; private set; }

    public DateTimeOffset? DeletedAt { get; private set; }

    /// <summary>The current roles, without the deleted ones.</summary>
    public IReadOnlyCollection<EventActorRole> Roles =>
        [.. _roles.Where(assigned => assigned.Role.DeletedAt is null)];

    public bool IsCreator => Roles.Any(assigned => assigned.Role.Kind == EventRoleKind.Creator);

    /// <summary>Returns whether at least one role of the member has the permission.</summary>
    public bool Can(Func<EventPermissions, bool> permission) =>
        Roles.Any(assigned => permission(assigned.Role.Permissions));

    /// <summary>Returns whether the member has every right that differs between the two sets.</summary>
    internal bool CanChange(EventPermissions from, EventPermissions to) =>
        EventPermissions.Rights.All(right => right(from) == right(to) || Can(right));

    /// <summary>Replaces the current roles. The assignments of deleted roles stay for the history (ADR-018).</summary>
    internal void SetRoles(IReadOnlyCollection<EventRole> roles)
    {
        _roles.RemoveAll(assigned => assigned.Role.DeletedAt is null && !roles.Contains(assigned.Role));
        _roles.AddRange(roles
            .Where(role => _roles.All(assigned => assigned.RoleId != role.Id))
            .Select(role => new EventActorRole(Id, role))
            .ToList());
    }

    internal void Delete(DateTimeOffset now) => DeletedAt = now;
}
