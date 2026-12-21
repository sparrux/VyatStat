using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VyatStat.Identity.Domain.Invites;

namespace VyatStat.Identity.Infrastructure.Persistence.Configurations;

sealed class RegistrationInviteConfiguration : IEntityTypeConfiguration<RegistrationInvite>
{
    public void Configure(EntityTypeBuilder<RegistrationInvite> builder)
    {
        builder.ToTable("registration_invites");

        builder.Property(invite => invite.Code).HasMaxLength(RegistrationInvite.CodeLength);
    }
}
