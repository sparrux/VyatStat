using ErrorOr;
using VyatStat.Identity.Application.Features.Users.Queries.GetCurrentUser;
using VyatStat.Identity.Application.Features.Users.Queries.GetUsers;
using VyatStat.Kernel.Application.Pagination;

namespace VyatStat.Identity.Application.Features.Users.Abstractions;

/// <summary>User accounts, stored by ASP.NET Core Identity in the module's infrastructure.</summary>
interface IUserAccounts
{
    /// <summary>Creates a user with a password and no nickname, and returns the user id.</summary>
    /// <returns>The id, or <see cref="UserErrors.LoginTaken"/> if another user has the same login in any letter case.</returns>
    Task<ErrorOr<Guid>> Create(NewUser user, string password, CancellationToken cancellationToken);

    /// <summary>Reads an existing user. Users are never deleted, so a missing one is an exception.</summary>
    Task<UserDetails> GetDetails(Guid id, CancellationToken cancellationToken);

    /// <summary>Says whether the user has given a nickname.</summary>
    Task<bool> HasNickname(Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// Finds users by a part of the nickname ignoring case; every user if <paramref name="search"/> is empty. Users
    /// without a nickname are never found.
    /// </summary>
    Task<PagedResult<UserSummary>> Find(string? search, IPagedQuery paging, CancellationToken cancellationToken);

    /// <summary>Sets the nickname of an existing user.</summary>
    Task ChangeNickname(Guid id, string nickname, CancellationToken cancellationToken);

    /// <summary>
    /// Changes the password of an existing user, which ends every session of the user. A wrong current password counts
    /// as a failed login.
    /// </summary>
    /// <returns>Success, or <see cref="UserErrors.CurrentPasswordInvalid"/> if it is wrong or the user is locked out.</returns>
    Task<ErrorOr<Success>> ChangePassword(
        Guid id,
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken);

    /// <summary>
    /// Sets a new password without the current one, which ends every session of the user, and removes the lockout.
    /// </summary>
    /// <returns>Success, or <see cref="UserErrors.LoginNotFound"/> if no user has this login in any letter case.</returns>
    Task<ErrorOr<Success>> ResetPassword(string login, string newPassword, CancellationToken cancellationToken);
}

/// <summary>The data of a user to create.</summary>
/// <param name="Login">The login, unique ignoring case.</param>
/// <param name="Email">The optional email.</param>
sealed record NewUser(string Login, string? Email);
