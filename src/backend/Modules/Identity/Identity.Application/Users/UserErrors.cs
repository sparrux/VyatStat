using ErrorOr;

namespace VyatStat.Identity.Application.Users;

static class UserErrors
{
    public static readonly Error LoginTaken = Error.Conflict(
        code: "Identity.Login.Taken",
        description: "Another user already has this login.");

    // One error for a missing, wrong or replaced code: the response does not say which (USE_CASES).
    public static readonly Error InviteInvalid = Error.Forbidden(
        code: "Identity.Registration.InviteInvalid",
        description: "Registration needs a valid invite code.");
}
