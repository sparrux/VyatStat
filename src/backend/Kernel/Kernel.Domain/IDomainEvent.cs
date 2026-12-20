namespace VyatStat.Kernel.Domain;

/// <summary>
/// Marker for a domain event: a fact that happened inside an aggregate and matters to the rest of the module.
/// </summary>
/// <remarks>
/// Domain events are <c>sealed record</c> types declared in the module domain. An aggregate raises them with
/// <see cref="AggregateRoot.Raise(IDomainEvent)"/>; they are dispatched in-process before the changes are saved, in the
/// same transaction.
/// </remarks>
public interface IDomainEvent;
