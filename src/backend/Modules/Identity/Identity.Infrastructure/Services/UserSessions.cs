using ErrorOr;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using VyatStat.Identity.Application.Features.Sessions;
using VyatStat.Identity.Application.Features.Sessions.Abstractions;
using VyatStat.Identity.Infrastructure.Models;

namespace VyatStat.Identity.Infrastructure.Services;

sealed partial class UserSessions(
    SignInManager<User> signInManager,
    UserManager<User> userManager,
    ILogger<UserSessions> logger
) : IUserSessions
{
    public async Task<ErrorOr<Success>> Start(string login, string password, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByNameAsync(login);

        if (user is null || await userManager.IsLockedOutAsync(user))
        {
            // Identity does not check the password in these cases, and the fast answer would tell them from a wrong
            // password. Hashing takes as long as a check.
            userManager.PasswordHasher.HashPassword(user ?? new User(), password);
            return SessionErrors.InvalidCredentials;
        }

        var result = await signInManager.PasswordSignInAsync(user, password, isPersistent: true, lockoutOnFailure: true);

        if (result.Succeeded)
        {
            return Result.Success;
        }

        if (result.IsLockedOut)
        {
            LogLockedOut(logger, user.Id);
        }

        return SessionErrors.InvalidCredentials;
    }

    public async Task Start(Guid userId, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(userId.ToString())
            ?? throw new InvalidOperationException($"User {userId} does not exist.");

        await signInManager.SignInAsync(user, isPersistent: true);
    }

    public Task End(CancellationToken cancellationToken) => signInManager.SignOutAsync();

    [LoggerMessage(Level = LogLevel.Warning, Message = "User {UserId} is locked out after failed login attempts")]
    static partial void LogLockedOut(ILogger logger, Guid userId);
}
