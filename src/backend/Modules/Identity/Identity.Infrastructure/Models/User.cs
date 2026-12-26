using Microsoft.AspNetCore.Identity;

namespace VyatStat.Identity.Infrastructure.Models;

/// <summary>
/// A user of the project. ASP.NET Core Identity keeps the login (<see cref="IdentityUser{TKey}.UserName"/>), the
/// password hash, the lockout counters and the security stamp; the module adds the nickname (ADR-024).
/// </summary>
public sealed class User : IdentityUser<Guid>
{
    /// <summary>Creates a user with a new UUID v7 id (ADR-002).</summary>
    public User()
    {
        Id = Guid.CreateVersion7();
    }

    /// <summary>The display name; not unique. <c>null</c> until the user gives it after the registration.</summary>
    public string? Nickname { get; set; }
}
