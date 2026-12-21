using ErrorOr;

namespace VyatStat.Identity.Application.Features.Users;

static class UserErrors
{
    public static readonly Error LoginTaken = Error.Conflict(
        code: IdentityErrorCodes.Login.Taken,
        description: "Another user already has this login.");

    // One error for a missing, wrong or replaced code: the response does not say which (USE_CASES).
    public static readonly Error InviteInvalid = Error.Forbidden(
        code: IdentityErrorCodes.Registration.InviteInvalid,
        description: "Registration needs a valid invite code.");
}
