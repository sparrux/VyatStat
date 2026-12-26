using ErrorOr;
using VyatStat.Kernel.Application.Pipeline;

namespace VyatStat.Identity.Application.Features.Users;

static class UserErrors
{
    public static readonly Error LoginTaken = Error.Conflict(
        code: IdentityErrorCodes.Login.Taken,
        description: "Another user already has this login.");

    // Only for the CLI: a response of the API never says whether a login exists (USE_CASES).
    public static readonly Error LoginNotFound = Error.NotFound(
        code: IdentityErrorCodes.Login.NotFound,
        description: "No user has this login.");

    // A validation error, not 401: the session is valid, and the form shows the error next to the field. A lockout
    // gives the same error, as the login does.
    public static readonly Error CurrentPasswordInvalid = Error.Validation(
        code: IdentityErrorCodes.Password.CurrentInvalid,
        description: "The current password is wrong, or the user is locked out.",
        metadata: new Dictionary<string, object> { [ErrorMetadataKeys.Field] = "currentPassword" });

    public static readonly Error NicknameNotGiven = Error.Forbidden(
        code: IdentityErrorCodes.Nickname.NotGiven,
        description: "The user must give a nickname first.");

    // One error for a missing, wrong or replaced code: the response does not say which (USE_CASES).
    public static readonly Error InviteInvalid = Error.Forbidden(
        code: IdentityErrorCodes.Registration.InviteInvalid,
        description: "Registration needs a valid invite code.");
}
