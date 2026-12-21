using ErrorOr;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VyatStat.Identity.Application.Features.Users;
using VyatStat.Identity.Application.Features.Users.Abstractions;
using VyatStat.Identity.Application.Features.Users.Queries.GetCurrentUser;
using VyatStat.Identity.Infrastructure.Models;

namespace VyatStat.Identity.Infrastructure.Services;

sealed class UserAccounts(UserManager<User> userManager) : IUserAccounts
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

        throw new InvalidOperationException(
            $"Identity refused a validated user: {string.Join(", ", result.Errors.Select(error => error.Code))}.");
    }

    public Task<UserDetails> GetDetails(Guid id, CancellationToken cancellationToken) =>
        userManager.Users
            .AsNoTracking()
            .Where(user => user.Id == id)
            .Select(user => new UserDetails(user.Id, user.UserName!, user.Nickname, user.Email))
            .SingleAsync(cancellationToken);
}
