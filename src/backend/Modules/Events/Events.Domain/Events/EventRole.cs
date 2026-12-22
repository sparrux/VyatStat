using VyatStat.Kernel.Domain;

namespace VyatStat.Events.Domain.Events;

/// <summary>A role inside one event. The three built-in roles are created with the event.</summary>
public sealed class EventRole : Entity, ISoftDeletable
{
    EventRole(string name, EventRoleKind kind, EventPermissions permissions)
        : this(name, kind)
    {
        Permissions = permissions;
    }

    // For EF Core: it cannot pass a value object to a constructor and sets the permissions afterwards.
    EventRole(string name, EventRoleKind kind)
    {
        Name = name;
        Kind = kind;
        Permissions = null!;
    }

    /// <summary>For a built-in role it is the name of <see cref="Kind"/>: the client shows its own text for it.</summary>
    public string Name { get; private set; }

    public EventRoleKind Kind { get; private set; }

    public EventPermissions Permissions { get; private set; }

    public DateTimeOffset? DeletedAt { get; private set; }

    internal static EventRole Custom(string name, EventPermissions permissions) =>
        new(name, EventRoleKind.Custom, permissions);

    internal static EventRole Creator() => BuiltIn(EventRoleKind.Creator, EventPermissions.All);

    internal static EventRole Organizer() =>
        BuiltIn(EventRoleKind.Organizer, EventPermissions.All with { CanManageRoles = false });

    internal static EventRole Participant() => BuiltIn(EventRoleKind.Participant, EventPermissions.None);

    internal void Edit(string name, EventPermissions permissions)
    {
        Name = name;
        Permissions = permissions;
    }

    internal void Delete(DateTimeOffset now) => DeletedAt = now;

    static EventRole BuiltIn(EventRoleKind kind, EventPermissions permissions) =>
        new(kind.ToString(), kind, permissions);
}
