namespace VyatStat.Events.Domain.Events;

/// <summary>A role given to a member of the event.</summary>
public sealed class EventActorRole
{
    internal EventActorRole(Guid actorId, EventRole role)
    {
        ActorId = actorId;
        RoleId = role.Id;
        Role = role;
    }

    public Guid ActorId { get; private set; }

    public Guid RoleId { get; private set; }

    public EventRole Role { get; private set; }
}
