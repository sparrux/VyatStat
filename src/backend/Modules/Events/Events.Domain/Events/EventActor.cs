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

    public IReadOnlyCollection<EventActorRole> Roles => _roles.AsReadOnly();

    public bool IsCreator => _roles.Any(assigned => assigned.Role.Kind == EventRoleKind.Creator);

    /// <summary>Returns whether at least one role of the member has the permission.</summary>
    public bool Can(Func<EventPermissions, bool> permission) =>
        _roles.Any(assigned => permission(assigned.Role.Permissions));

    internal void Delete(DateTimeOffset now) => DeletedAt = now;
}
