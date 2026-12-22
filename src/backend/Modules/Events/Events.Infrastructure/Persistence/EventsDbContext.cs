using Microsoft.EntityFrameworkCore;
using VyatStat.Events.Application;
using VyatStat.Events.Domain.Events;
using VyatStat.Kernel.Infrastructure.Persistence;

namespace VyatStat.Events.Infrastructure.Persistence;

/// <summary>The context of the Events module, schema <c>events</c>.</summary>
sealed class EventsDbContext(DbContextOptions<EventsDbContext> options)
    : ModuleDbContext(options, Schema), IModuleDbContext, IEventsDbContext
{
    public static string Schema => "events";

    public DbSet<Event> Events => Set<Event>();
}
