using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using VyatStat.Kernel.Application.DomainEvents;
using VyatStat.Kernel.Domain;

namespace VyatStat.Kernel.Infrastructure.DomainEvents;

// Calls the IDomainEventHandler<T> implementations registered in the current scope for a domain event.
sealed class DomainEventDispatcher(IServiceProvider services)
{
    static readonly ConcurrentDictionary<Type, HandlerInvoker> _invokers = new();

    public Task DispatchAsync(IDomainEvent domainEvent, CancellationToken cancellationToken)
    {
        var invoker = _invokers.GetOrAdd(
            domainEvent.GetType(),
            eventType => (HandlerInvoker)Activator.CreateInstance(
                typeof(HandlerInvoker<>).MakeGenericType(eventType))!);

        return invoker.InvokeAsync(services, domainEvent, cancellationToken);
    }

    abstract class HandlerInvoker
    {
        public abstract Task InvokeAsync(
            IServiceProvider services,
            IDomainEvent domainEvent,
            CancellationToken cancellationToken);
    }

    sealed class HandlerInvoker<TEvent> : HandlerInvoker
        where TEvent : IDomainEvent
    {
        public override async Task InvokeAsync(
            IServiceProvider services,
            IDomainEvent domainEvent,
            CancellationToken cancellationToken)
        {
            foreach (var handler in services.GetServices<IDomainEventHandler<TEvent>>())
            {
                await handler.HandleAsync((TEvent)domainEvent, cancellationToken);
            }
        }
    }
}
