using ErrorOr;

namespace VyatStat.Identity.Application.Invites;

static class InviteErrors
{
    public static readonly Error NotGenerated = Error.NotFound(
        code: "Identity.Invite.NotGenerated",
        description: "No registration invite code has been generated yet.");
}
