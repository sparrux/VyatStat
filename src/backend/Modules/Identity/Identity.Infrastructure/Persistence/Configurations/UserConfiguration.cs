using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VyatStat.Identity.Domain.Users;
using VyatStat.Identity.Infrastructure.Models;

namespace VyatStat.Identity.Infrastructure.Persistence.Configurations;

sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users");

        builder.Property(user => user.UserName).HasMaxLength(UserConstraints.LoginMaxLength);
        builder.Property(user => user.NormalizedUserName).HasMaxLength(UserConstraints.LoginMaxLength);
        builder.Property(user => user.Nickname).HasMaxLength(UserConstraints.NicknameMaxLength);

        // The unique login index ignores letter case: Identity stores the upper-case login in NormalizedUserName.
        builder.HasIndex(user => user.NormalizedUserName).HasDatabaseName("ix_users_normalized_user_name");
        builder.HasIndex(user => user.NormalizedEmail).HasDatabaseName("ix_users_normalized_email");
    }
}
