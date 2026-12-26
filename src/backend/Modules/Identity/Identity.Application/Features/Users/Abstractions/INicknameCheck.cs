using ErrorOr;

namespace VyatStat.Identity.Application.Features.Users.Abstractions;

/// <summary>
/// Says whether the signed-in user has given a nickname. Until then only the user's own account works (USE_CASES).
/// </summary>
public interface INicknameCheck
{
    /// <summary>Checks the signed-in user.</summary>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    /// <returns>Success, or a forbidden error if there is no nickname yet.</returns>
    Task<ErrorOr<Success>> Check(CancellationToken cancellationToken);
}
