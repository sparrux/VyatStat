using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VyatStat.Events.Application.Features.Events.Abstractions;
using VyatStat.Events.Infrastructure.Persistence;
using VyatStat.Events.Infrastructure.Services;
using VyatStat.Kernel.Infrastructure;

namespace VyatStat.Events.Infrastructure;

/// <summary>Registers the Events module in the host.</summary>
public static class EventsModule
{
    /// <summary>Adds the module database (schema <c>events</c>, migrations at startup) and the event storage.</summary>
    /// <param name="builder">The host builder.</param>
    /// <returns>The same host builder.</returns>
    public static IHostApplicationBuilder AddEventsModule(this IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.AddModuleDbContext<EventsDbContext>();

        builder.Services.AddScoped<IEventRepository, EventRepository>();

        return builder;
    }
}
