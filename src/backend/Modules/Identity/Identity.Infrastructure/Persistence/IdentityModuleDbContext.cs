using ErrorOr;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VyatStat.Identity.Application;
using VyatStat.Identity.Domain.Invites;
using VyatStat.Identity.Infrastructure.Models;
using VyatStat.Kernel.Infrastructure.Persistence;

namespace VyatStat.Identity.Infrastructure.Persistence;

/// <summary>
/// The context of the Identity module, schema <c>identity</c>. It derives from the EF Core store of ASP.NET Core
/// Identity (users without roles) instead of <see cref="ModuleDbContext"/>, so it applies the module conventions itself.
/// </summary>
public sealed class IdentityModuleDbContext(DbContextOptions<IdentityModuleDbContext> options)
    : IdentityUserContext<User, Guid>(options), IModuleDbContext, IIdentityDbContext, IDataProtectionKeyContext
{
    /// <inheritdoc />
    public static string Schema => "identity";

    /// <summary>The Data Protection keys of the application (ADR-021).</summary>
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    // Explicit: the context is public for the host, the invites are not.
    DbSet<RegistrationInvite> IIdentityDbContext.RegistrationInvites => Set<RegistrationInvite>();

    /// <inheritdoc />
    public Task<ErrorOr<Success>> Save(CancellationToken cancellationToken) =>
        this.SaveUnitOfWorkAsync(cancellationToken);

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.HasDefaultSchema(Schema);

        // The Identity model first, then the module's configurations change it: table names, lengths.
        base.OnModelCreating(builder);

        // The context has a passkeys set, but schema version 2 (IdentityModule) does not map it.
        builder.Ignore<IdentityUserPasskey<Guid>>();

        // Identity names its tables, indexes and keys itself (AspNetUsers, UserNameIndex); here they get the
        // snake_case names of the rest of the database.
        builder.Entity<IdentityUserClaim<Guid>>().ToTable("user_claims");
        builder.Entity<IdentityUserLogin<Guid>>().ToTable("user_logins");
        builder.Entity<IdentityUserToken<Guid>>().ToTable("user_tokens");
        builder.Entity<DataProtectionKey>().ToTable("data_protection_keys");
        RenameUserForeignKey<IdentityUserClaim<Guid>>(builder, "user_claims");
        RenameUserForeignKey<IdentityUserLogin<Guid>>(builder, "user_logins");
        RenameUserForeignKey<IdentityUserToken<Guid>>(builder, "user_tokens");

        builder.ApplyConfigurationsFromAssembly(typeof(IdentityModuleDbContext).Assembly);

        builder.ApplyKernelConventions();
    }

    static void RenameUserForeignKey<TEntity>(ModelBuilder builder, string table)
        where TEntity : class
    {
        var foreignKey = builder.Entity<TEntity>().Metadata.GetForeignKeys()
            .Single(key => key.PrincipalEntityType.ClrType == typeof(User));
        foreignKey.SetConstraintName($"fk_{table}_users_user_id");
    }
}
