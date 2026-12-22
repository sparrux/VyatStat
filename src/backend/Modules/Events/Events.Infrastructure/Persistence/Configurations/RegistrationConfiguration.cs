using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VyatStat.Events.Domain.Events;

namespace VyatStat.Events.Infrastructure.Persistence.Configurations;

sealed class RegistrationConfiguration : IEntityTypeConfiguration<Registration>
{
    public void Configure(EntityTypeBuilder<Registration> builder)
    {
        builder.ToTable("registrations");

        // The resolved applications stay as history, but only one may wait for a decision.
        builder.HasIndex("EventId", nameof(Registration.UserId))
            .IsUnique()
            .HasFilter("status = 'Pending'");

        // The filtered index above does not help to load all applications of an event.
        builder.HasIndex("EventId");
    }
}
