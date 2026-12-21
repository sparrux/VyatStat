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
using VyatStat.Kernel.Infrastructure.Persistence;

namespace VyatStat.Identity.Infrastructure.Services;

sealed class UserAccounts(UserManager<User> userManager, ILogger<UserAccounts> logger) : IUserAccounts
{
    public async Task<ErrorOr<Guid>> Create(NewUser user, string password, CancellationToken cancellationToken)
    {
        var account = new User
        {
            UserName = user.Login,
            Nickname = user.Nickname,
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
            .SingleAsync(cancellationToken);

    public Task<PagedResult<UserSummary>> Find(
        string? search,
        IPagedQuery paging,
        CancellationToken cancellationToken)
    {
        var users = userManager.Users.AsNoTracking();

        if (!string.IsNullOrEmpty(search))
        {
            var pattern = LikePattern.Contains(search);
            users = users.Where(user => EF.Functions.ILike(user.Nickname, pattern, LikePattern.Escape));
        }

        return users
            .OrderBy(user => user.Nickname)
            .ThenBy(user => user.Id)
            .Select(user => new UserSummary(user.Id, user.Nickname))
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
