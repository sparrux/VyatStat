using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VyatStat.Events.Domain.Events;
using VyatStat.Kernel.Infrastructure.Persistence;

namespace VyatStat.Events.Infrastructure.Persistence.Configurations;

sealed class EventActorRoleConfiguration : IEntityTypeConfiguration<EventActorRole>
{
    public void Configure(EntityTypeBuilder<EventActorRole> builder)
    {
        builder.ToTable("event_actor_roles");

        builder.HasKey(assigned => new { assigned.ActorId, assigned.RoleId });

        builder.HasOne(assigned => assigned.Role)
            .WithMany()
            .HasForeignKey(assigned => assigned.RoleId)
            .HasConstraintName("fk_event_actor_roles_event_roles_role_id")
            .OnDelete(DeleteBehavior.Restrict);

        // Not soft-deletable itself, but hidden together with a deleted role: Role is never null.
        builder.HasQueryFilter(QueryFilters.SoftDelete, assigned => assigned.Role.DeletedAt == null);
    }
}
