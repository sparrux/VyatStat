namespace VyatStat.Kernel.Domain;

/// <summary>
/// Base type for aggregate roots: the only entity of an aggregate that is loaded and saved directly.
/// </summary>
/// <remarks>
/// The aggregate collects the domain events it raises in <see cref="DomainEvents"/>, in the order they were raised.
/// Before the changes are saved, the infrastructure takes them, calls <see cref="ClearDomainEvents"/> and dispatches
/// them.
/// </remarks>
public abstract class AggregateRoot : Entity
{
    readonly List<IDomainEvent> _domainEvents = [];

    /// <summary>
    /// Domain events raised by the aggregate and not dispatched yet, in the order they were raised.
    /// </summary>
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    /// <summary>
    /// Removes all collected domain events, after they have been dispatched.
    /// </summary>
    public void ClearDomainEvents() => _domainEvents.Clear();

    /// <summary>
    /// Records a domain event raised by a method of the aggregate.
    /// </summary>
    /// <param name="domainEvent">The event to record.</param>
    protected void Raise(IDomainEvent domainEvent)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);

        _domainEvents.Add(domainEvent);
    }
}
