using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VyatStat.Events.Domain.Events;

namespace VyatStat.Events.Infrastructure.Persistence.Configurations;

sealed class EventActorConfiguration : IEntityTypeConfiguration<EventActor>
{
    public void Configure(EntityTypeBuilder<EventActor> builder)
    {
        builder.ToTable("event_actors");

        // A user is a member once, but may come back after leaving: that is a new row (ADR-018).
        builder.HasIndex("EventId", nameof(EventActor.UserId))
            .IsUnique()
            .HasFilter("deleted_at IS NULL");

        builder.HasMany(actor => actor.Roles).WithOne().HasForeignKey(assigned => assigned.ActorId);
    }
}
