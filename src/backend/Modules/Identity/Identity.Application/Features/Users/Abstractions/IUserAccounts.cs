using ErrorOr;
using VyatStat.Identity.Application.Features.Users.Queries.GetCurrentUser;

namespace VyatStat.Identity.Application.Features.Users.Abstractions;

/// <summary>User accounts, stored by ASP.NET Core Identity in the module's infrastructure.</summary>
interface IUserAccounts
{
    /// <summary>Creates a user with a password and returns the user id.</summary>
    /// <returns>The id, or <see cref="UserErrors.LoginTaken"/> if another user has the same login in any letter case.</returns>
    Task<ErrorOr<Guid>> Create(NewUser user, string password, CancellationToken cancellationToken);

    /// <summary>Reads an existing user. Users are never deleted, so a missing one is an exception.</summary>
    Task<UserDetails> GetDetails(Guid id, CancellationToken cancellationToken);
}

/// <summary>The data of a user to create.</summary>
/// <param name="Login">The login, unique ignoring case.</param>
/// <param name="Nickname">The display name.</param>
/// <param name="Email">The optional email.</param>
sealed record NewUser(string Login, string Nickname, string? Email);
