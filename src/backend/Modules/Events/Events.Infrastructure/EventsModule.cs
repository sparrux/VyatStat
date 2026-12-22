using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VyatStat.Events.Application.Features.Events.Abstractions;
using VyatStat.Events.Application.Features.Events.Commands.CreateEvent;
using VyatStat.Events.Infrastructure.Persistence;
using VyatStat.Events.Infrastructure.Services;
using VyatStat.Kernel.Application;
using VyatStat.Kernel.Infrastructure;

namespace VyatStat.Events.Infrastructure;

/// <summary>Registers the Events module in the host.</summary>
public static class EventsModule
{
    /// <summary>
    /// Adds the module database (schema <c>events</c>, migrations at startup), the event storage and the module's
    /// command handlers.
    /// </summary>
    /// <param name="builder">The host builder.</param>
    /// <returns>The same host builder.</returns>
    public static IHostApplicationBuilder AddEventsModule(this IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.AddModuleDbContext<EventsDbContext>();

        builder.Services.AddScoped<IEventReader, EventReader>();
        builder.Services.AddScoped<IEventRepository, EventRepository>();
        builder.Services.AddHandlers(typeof(CreateEventCommand).Assembly);

        return builder;
    }
}
