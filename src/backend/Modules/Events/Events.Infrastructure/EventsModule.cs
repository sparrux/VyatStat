using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VyatStat.Events.Application;
using VyatStat.Events.Application.Features.Events.Commands.CreateEvent;
using VyatStat.Events.Infrastructure.BackgroundJobs;
using VyatStat.Events.Infrastructure.Persistence;
using VyatStat.Kernel.Application;
using VyatStat.Kernel.Infrastructure;

namespace VyatStat.Events.Infrastructure;

/// <summary>Registers the Events module in the host.</summary>
public static class EventsModule
{
    /// <summary>
    /// Adds the module database (schema <c>events</c>, migrations at startup), the module's command
    /// handlers and the background job of time-based transitions.
    /// </summary>
    /// <param name="builder">The host builder.</param>
    /// <returns>The same host builder.</returns>
    public static IHostApplicationBuilder AddEventsModule(this IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.AddModuleDbContext<EventsDbContext>();

        builder.Services.AddScoped<IEventsDbContext>(services => services.GetRequiredService<EventsDbContext>());
        builder.Services.AddHandlers(typeof(CreateEventCommand).Assembly);
        builder.Services.AddHostedService<EventTransitionsJob>();

        return builder;
    }
}
