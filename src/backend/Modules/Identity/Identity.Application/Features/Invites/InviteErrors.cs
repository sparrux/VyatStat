using ErrorOr;

namespace VyatStat.Identity.Application.Features.Invites;

static class InviteErrors
{
    public static readonly Error NotGenerated = Error.NotFound(
        code: IdentityErrorCodes.Invite.NotGenerated,
        description: "No registration invite code has been generated yet.");
}
