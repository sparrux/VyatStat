namespace VyatStat.Events.Domain.Events;

/// <summary>A role given to a member of the event.</summary>
public sealed class EventActorRole
{
    internal EventActorRole(Guid actorId, EventRole role)
        : this(actorId, role.Id)
    {
        Role = role;
    }

    // For EF Core: it loads the role afterwards.
    EventActorRole(Guid actorId, Guid roleId)
    {
        ActorId = actorId;
        RoleId = roleId;
        Role = null!;
    }

    public Guid ActorId { get; private set; }

    public Guid RoleId { get; private set; }

    public EventRole Role { get; private set; }
}
