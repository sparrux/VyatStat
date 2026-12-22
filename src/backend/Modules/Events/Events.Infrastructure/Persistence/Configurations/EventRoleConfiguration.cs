using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VyatStat.Events.Domain.Events;

namespace VyatStat.Events.Infrastructure.Persistence.Configurations;

sealed class EventRoleConfiguration : IEntityTypeConfiguration<EventRole>
{
    public void Configure(EntityTypeBuilder<EventRole> builder)
    {
        builder.ToTable("event_roles");

        builder.Property(role => role.Name).HasMaxLength(EventConstraints.RoleNameMaxLength);

        // One boolean column per right (ADR-004).
        builder.ComplexProperty(role => role.Permissions, permissions =>
        {
            permissions.Property(value => value.CanEditInfo).HasColumnName("can_edit_info");
            permissions.Property(value => value.CanPublish).HasColumnName("can_publish");
            permissions.Property(value => value.CanCancel).HasColumnName("can_cancel");
            permissions.Property(value => value.CanChangeRegistrationStatus)
                .HasColumnName("can_change_registration_status");
            permissions.Property(value => value.CanManageRegistrations).HasColumnName("can_manage_registrations");
            permissions.Property(value => value.CanAddActors).HasColumnName("can_add_actors");
            permissions.Property(value => value.CanRemoveActors).HasColumnName("can_remove_actors");
            permissions.Property(value => value.CanAssignRoles).HasColumnName("can_assign_roles");
            permissions.Property(value => value.CanManageRoles).HasColumnName("can_manage_roles");
        });
    }
}
