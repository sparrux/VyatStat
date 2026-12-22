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

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        UpdateChangedAggregates();

        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        UpdateChangedAggregates();

        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    // For the search by a part of the name. The extension belongs to the whole database, not to the schema of the module.
    protected override void ConfigureModel(ModelBuilder modelBuilder) =>
        modelBuilder.HasPostgresExtension("pg_trgm");

    // The version of the aggregate is that of the events row (ADR-026). A change of a member, a role or an application
    // alone does not touch the row, so it is updated on purpose: otherwise an application submitted while the event
    // starts would stay pending forever. A command changes one event, so every tracked one is the changed one.
    void UpdateChangedAggregates()
    {
        var entries = ChangeTracker.Entries().ToList();
        if (entries.All(entry => entry.State == EntityState.Unchanged))
        {
            return;
        }

        foreach (var entry in entries.Where(entry => entry is { Entity: Event, State: EntityState.Unchanged }))
        {
            entry.State = EntityState.Modified;
        }
    }
}
