using ErrorOr;

namespace VyatStat.Identity.Application.Features.Sessions;

static class SessionErrors
{
    // One error for an unknown login, a wrong password and a locked out user: the response does not say whether the
    // login exists (USE_CASES).
    public static readonly Error InvalidCredentials = Error.Unauthorized(
        code: IdentityErrorCodes.Session.InvalidCredentials,
        description: "The login or the password is wrong, or the user is locked out.");
}
