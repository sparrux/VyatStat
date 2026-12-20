using System.Reflection;
using ErrorOr;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VyatStat.Kernel.Application.DomainEvents;
using VyatStat.Kernel.Application.Pipeline.Commands;
using VyatStat.Kernel.Application.Pipeline.Validation;

namespace VyatStat.Kernel.Application;

/// <summary>
/// Registers command and query handlers of a module with the pipeline (ADR-010) and its domain event handlers.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Finds every <see cref="ICommandHandler{TCommand, TResult}"/> implementation, every FluentValidation validator and
    /// every <see cref="IDomainEventHandler{TEvent}"/> implementation in <paramref name="assembly"/> and registers them
    /// as scoped services.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A resolved <see cref="ICommandHandler{TCommand, TResult}"/> is the handler wrapped in the pipeline, outer to
    /// inner: logging, validation, handler. For a command that implements <see cref="ICommand"/> the short form
    /// <see cref="ICommandHandler{TCommand}"/> is registered too and runs the same pipeline.
    /// </para>
    /// <para>
    /// Handlers and validators may be <c>internal</c>. A domain event may have several handlers; a command with more
    /// than one handler is a programming error and fails at startup. Registers <see cref="TimeProvider.System"/> if
    /// no <see cref="TimeProvider"/> is registered yet. Logging must be registered by the host.
    /// </para>
    /// </remarks>
    /// <param name="services">The service collection.</param>
    /// <param name="assembly">The module's <c>Application</c> assembly.</param>
    /// <returns>The same service collection.</returns>
    public static IServiceCollection AddHandlers(this IServiceCollection services, Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(assembly);

        services.TryAddSingleton(TimeProvider.System);

        var types = assembly.GetTypes().Where(IsConcreteClass).ToList();

        foreach (var type in types)
        {
            foreach (var handlerInterface in ClosedInterfaces(type, typeof(ICommandHandler<,>)))
            {
                AddHandler(services, type, handlerInterface);
            }

            foreach (var validatorInterface in ClosedInterfaces(type, typeof(IValidator<>)))
            {
                services.AddScoped(validatorInterface, type);
            }

            foreach (var eventHandlerInterface in ClosedInterfaces(type, typeof(IDomainEventHandler<>)))
            {
                services.AddScoped(eventHandlerInterface, type);
            }
        }

        return services;
    }

    static void AddHandler(IServiceCollection services, Type handlerType, Type handlerInterface)
    {
        if (services.Any(descriptor => descriptor.ServiceType == handlerInterface))
        {
            throw new InvalidOperationException(
                $"{handlerInterface} is already registered; {handlerType} is a second handler for the same command.");
        }

        var genericArguments = handlerInterface.GetGenericArguments();
        var commandType = genericArguments[0];
        var resultType = genericArguments[1];

        var validationType = typeof(ValidationCommandHandlerDecorator<,>).MakeGenericType(commandType, resultType);
        var loggingType = typeof(LoggingCommandHandlerDecorator<,>).MakeGenericType(commandType, resultType);

        services.AddScoped(handlerType);
        services.AddScoped(handlerInterface, provider =>
        {
            var handler = provider.GetRequiredService(handlerType);
            var validated = ActivatorUtilities.CreateInstance(provider, validationType, handler);

            return ActivatorUtilities.CreateInstance(provider, loggingType, validated);
        });

        if (resultType == typeof(Success) && typeof(ICommand).IsAssignableFrom(commandType))
        {
            var shortInterface = typeof(ICommandHandler<>).MakeGenericType(commandType);
            var adapterType = typeof(CommandHandlerAdapter<>).MakeGenericType(commandType);

            services.AddScoped(shortInterface, provider =>
            {
                var pipeline = provider.GetRequiredService(handlerInterface);

                return ActivatorUtilities.CreateInstance(provider, adapterType, pipeline);
            });
        }
    }

    static bool IsConcreteClass(Type type) =>
        type is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false };

    static IEnumerable<Type> ClosedInterfaces(Type type, Type openInterface) =>
        type.GetInterfaces().Where(item => item.IsGenericType && item.GetGenericTypeDefinition() == openInterface);
}
