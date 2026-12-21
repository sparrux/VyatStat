using ErrorOr;

namespace VyatStat.Identity.Application.Features.Sessions.Abstractions;

/// <summary>The session cookie of the current client (ADR-021), implemented by the module's infrastructure.</summary>
interface IUserSessions
{
    /// <summary>Checks the password, counts failed attempts and starts a session.</summary>
    /// <returns>Success, or <see cref="SessionErrors.InvalidCredentials"/>.</returns>
    Task<ErrorOr<Success>> Start(string login, string password, CancellationToken cancellationToken);

    /// <summary>Starts a session of a user who has just registered, without a password check.</summary>
    Task Start(Guid userId, CancellationToken cancellationToken);

    /// <summary>Keeps the session of the current client after its user's security stamp has changed.</summary>
    Task Renew(Guid userId, CancellationToken cancellationToken);

    /// <summary>Ends the session of the current client; other sessions of the user stay.</summary>
    Task End(CancellationToken cancellationToken);
}
