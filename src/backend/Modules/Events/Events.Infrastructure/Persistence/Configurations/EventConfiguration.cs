using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VyatStat.Events.Domain.Events;

namespace VyatStat.Events.Infrastructure.Persistence.Configurations;

sealed class EventConfiguration : IEntityTypeConfiguration<Event>
{
    public void Configure(EntityTypeBuilder<Event> builder)
    {
        builder.ToTable("events");

        builder.Property(item => item.Name).HasMaxLength(EventConstraints.NameMaxLength);
        builder.Property(item => item.Description).HasMaxLength(EventConstraints.DescriptionMaxLength);

        // For the search by a part of the name: a usual index cannot serve ILIKE '%text%'.
        builder.HasIndex(item => item.Name).HasMethod("gin").HasOperators("gin_trgm_ops");

        // The properties have no setters, so EF Core does not map them by itself.
        builder.ComplexProperty(item => item.Schedule, schedule =>
        {
            schedule.Property(value => value.StartsAt).HasColumnName("starts_at");
            schedule.Property(value => value.EndsAt).HasColumnName("ends_at");
            schedule.Property(value => value.TimeZoneId).HasColumnName("time_zone_id");
        });

        // The system column of PostgreSQL that changes with every update of the row (ADR-026).
        builder.Property<uint>("Version").HasColumnName("xmin").IsRowVersion();

        builder.HasMany(item => item.Roles).WithOne().HasForeignKey("EventId").IsRequired();
        builder.HasMany(item => item.Registrations).WithOne().HasForeignKey("EventId").IsRequired();
        builder.HasMany(item => item.Actors).WithOne().HasForeignKey("EventId").IsRequired();
    }
}
