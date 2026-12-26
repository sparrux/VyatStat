using ErrorOr;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using VyatStat.Identity.Application.Features.Users;
using VyatStat.Identity.Application.Features.Users.Abstractions;
using VyatStat.Identity.Application.Features.Users.Queries.GetCurrentUser;
using VyatStat.Identity.Application.Features.Users.Queries.GetUsers;
using VyatStat.Identity.Infrastructure.Models;
using VyatStat.Kernel.Application.Pagination;
using VyatStat.Kernel.Application.Persistence;

namespace VyatStat.Identity.Infrastructure.Services;

sealed class UserAccounts(UserManager<User> userManager, ILogger<UserAccounts> logger) : IUserAccounts
{
    public async Task<ErrorOr<Guid>> Create(NewUser user, string password, CancellationToken cancellationToken)
    {
        var account = new User
        {
            UserName = user.Login,
            Email = user.Email,
        };

        var result = await userManager.CreateAsync(account, password);

        if (result.Succeeded)
        {
            return account.Id;
        }

        // The validator has checked the data, so a login taken in another letter case is the only expected error.
        // A concurrent registration with the same login fails on the unique index instead and becomes a 500.
        if (result.Errors.Any(error => error.Code == nameof(IdentityErrorDescriber.DuplicateUserName)))
        {
            return UserErrors.LoginTaken;
        }

        throw Refused(result);
    }

    public Task<UserDetails> GetDetails(Guid id, CancellationToken cancellationToken) =>
        userManager.Users
            .AsNoTracking()
            .Where(user => user.Id == id)
            .Select(user => new UserDetails(user.Id, user.UserName!, user.Nickname, user.Email))
            .FirstAsync(cancellationToken);

    public Task<bool> HasNickname(Guid id, CancellationToken cancellationToken) =>
        userManager.Users.AnyAsync(user => user.Id == id && user.Nickname != null, cancellationToken);

    public Task<PagedResult<UserSummary>> Find(
        string? search,
        IPagedQuery paging,
        CancellationToken cancellationToken)
    {
        var users = userManager.Users.AsNoTracking().Where(user => user.Nickname != null);

        if (!string.IsNullOrEmpty(search))
        {
            var pattern = LikePattern.Contains(search);
            users = users.Where(user => EF.Functions.ILike(user.Nickname!, pattern, LikePattern.Escape));
        }

        return users
            .OrderBy(user => user.Nickname)
            .ThenBy(user => user.Id)
            .Select(user => new UserSummary(user.Id, user.Nickname!))
            .ToPagedResultAsync(paging, cancellationToken);
    }

    public async Task ChangeNickname(Guid id, string nickname, CancellationToken cancellationToken)
    {
        var user = await GetUser(id);
        user.Nickname = nickname;
        ThrowIfRefused(await userManager.UpdateAsync(user));
    }

    public async Task<ErrorOr<Success>> ChangePassword(
        Guid id,
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken)
    {
        var user = await GetUser(id);

        if (await userManager.IsLockedOutAsync(user))
        {
            return UserErrors.CurrentPasswordInvalid;
        }

        var result = await userManager.ChangePasswordAsync(user, currentPassword, newPassword);

        if (result.Errors.Any(error => error.Code == nameof(IdentityErrorDescriber.PasswordMismatch)))
        {
            // Counted together with the failed logins: an open session must not help to guess the password.
            await userManager.AccessFailedAsync(user);

            if (await userManager.IsLockedOutAsync(user))
            {
                logger.LogWarning("User {UserId} is locked out after failed password changes", user.Id);
            }

            return UserErrors.CurrentPasswordInvalid;
        }

        ThrowIfRefused(result);
        await userManager.ResetAccessFailedCountAsync(user);
        return Result.Success;
    }

    public async Task<ErrorOr<Success>> ResetPassword(
        string login,
        string newPassword,
        CancellationToken cancellationToken)
    {
        var user = await userManager.FindByNameAsync(login);

        if (user is null)
        {
            return UserErrors.LoginNotFound;
        }

        // Not ResetPasswordAsync: it needs a token provider, and the token would go nowhere. The new security stamp
        // ends the sessions, and its update saves the other changes too, all at once.
        user.PasswordHash = userManager.PasswordHasher.HashPassword(user, newPassword);
        user.AccessFailedCount = 0;
        user.LockoutEnd = null;
        ThrowIfRefused(await userManager.UpdateSecurityStampAsync(user));

        logger.LogInformation("The password of user {UserId} is reset", user.Id);
        return Result.Success;
    }

    async Task<User> GetUser(Guid id) =>
        await userManager.FindByIdAsync(id.ToString())
        ?? throw new InvalidOperationException($"User {id} does not exist.");

    static void ThrowIfRefused(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw Refused(result);
        }
    }

    static InvalidOperationException Refused(IdentityResult result) =>
        new($"Identity refused validated data: {string.Join(", ", result.Errors.Select(error => error.Code))}.");
}
