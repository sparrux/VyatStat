using System.Diagnostics.CodeAnalysis;
using VyatStat.Kernel.Domain;

namespace VyatStat.Kernel.Application.DomainEvents;

/// <summary>
/// Reacts to a domain event raised by an aggregate of the same module.
/// </summary>
/// <remarks>
/// <para>
/// Handlers run in-process while the module <c>DbContext</c> saves changes, before the changes are written: what a
/// handler changes in tracked entities is saved in the same transaction as the aggregate that raised the event.
/// If a handler throws, nothing is saved.
/// </para>
/// <para>
/// A handler does not call <c>SaveChangesAsync</c> and has no side effects outside the module database (email,
/// HTTP calls): the save may still fail after the handler has run. An event may have any number of handlers; their
/// order is not defined. Handlers are registered by <c>AddHandlers</c> as scoped services.
/// </para>
/// </remarks>
/// <typeparam name="TEvent">The domain event type.</typeparam>
[SuppressMessage(
    "Naming",
    "CA1711:Identifiers should not have incorrect suffix",
    Justification = "Handles a domain event, not a .NET event; the name is the DDD term used across the docs.")]
public interface IDomainEventHandler<in TEvent>
    where TEvent : IDomainEvent
{
    /// <summary>
    /// Handles the event.
    /// </summary>
    /// <param name="domainEvent">The event raised by the aggregate.</param>
    /// <param name="cancellationToken">Cancels the save.</param>
    /// <returns>A task that completes when the event is handled.</returns>
    Task HandleAsync(TEvent domainEvent, CancellationToken cancellationToken);
}
