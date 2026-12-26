using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VyatStat.Identity.Application;
using VyatStat.Identity.Application.Features.Sessions.Abstractions;
using VyatStat.Identity.Application.Features.Users;
using VyatStat.Identity.Application.Features.Users.Abstractions;
using VyatStat.Identity.Application.Features.Users.Commands.RegisterUser;
using VyatStat.Identity.Contracts;
using VyatStat.Identity.Domain.Users;
using VyatStat.Identity.Infrastructure.Models;
using VyatStat.Identity.Infrastructure.Persistence;
using VyatStat.Identity.Infrastructure.Services;
using VyatStat.Kernel.Application;
using VyatStat.Kernel.Infrastructure;

namespace VyatStat.Identity.Infrastructure;

/// <summary>Registers the Identity module in the host.</summary>
public static class IdentityModule
{
    /// <summary>
    /// Adds the module database (schema <c>identity</c>, migrations at startup), ASP.NET Core Identity for
    /// <see cref="User"/> with lockout and session checks, the Data Protection keys in the module database and the
    /// module's command handlers. The session cookie itself is set up by the module's Api project.
    /// </summary>
    /// <param name="builder">The host builder.</param>
    /// <returns>The same host builder.</returns>
    public static IHostApplicationBuilder AddIdentityModule(this IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.AddModuleDbContext<IdentityModuleDbContext>();

        builder.Services
            .AddIdentityCore<User>(options =>
            {
                // Version 3 adds the passkeys table, and 0.1.0 has only the login and the password.
                options.Stores.SchemaVersion = IdentitySchemaVersions.Version2;

                options.User.AllowedUserNameCharacters = UserConstraints.LoginAllowedCharacters;
                options.User.RequireUniqueEmail = false;

                // The password rules are checked by the command validator with the module's error codes; Identity
                // would count only ASCII letters as uppercase.
                options.Password.RequiredLength = UserConstraints.PasswordMinLength;
                options.Password.RequiredUniqueChars = 1;
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;

                options.Lockout.MaxFailedAccessAttempts = UserConstraints.MaxFailedLogins;
                options.Lockout.DefaultLockoutTimeSpan = UserConstraints.LockoutDuration;
            })
            .AddEntityFrameworkStores<IdentityModuleDbContext>()
            .AddSignInManager();

        // How soon the other sessions end after the security stamp changes (ADR-021).
        builder.Services.Configure<SecurityStampValidatorOptions>(options =>
            options.ValidationInterval = TimeSpan.FromMinutes(1));

        // The keys encrypt the session and CSRF cookies: in the database they survive a new container (ADR-021).
        builder.Services
            .AddDataProtection()
            .SetApplicationName("VyatStat")
            .PersistKeysToDbContext<IdentityModuleDbContext>();

        builder.Services.AddScoped<IIdentityDbContext>(services =>
            services.GetRequiredService<IdentityModuleDbContext>());
        builder.Services.AddScoped<IUserAccounts, UserAccounts>();
        builder.Services.AddScoped<INicknameCheck, NicknameCheck>();
        builder.Services.AddScoped<IUserSessions, UserSessions>();
        builder.Services.AddScoped<IUserDirectory, UserDirectory>();
        builder.Services.AddHandlers(typeof(RegisterUserCommand).Assembly);

        return builder;
    }
}
