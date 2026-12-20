using ErrorOr;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Identity.Application.Invites.GetInviteCode;

sealed class GetInviteCodeQueryHandler(IRegistrationInvites invites) : ICommandHandler<GetInviteCodeQuery, string>
{
    public async Task<ErrorOr<string>> Handle(GetInviteCodeQuery query, CancellationToken cancellationToken)
    {
        var invite = await invites.Find(cancellationToken);
        return invite is null ? InviteErrors.NotGenerated : invite.Code;
    }
}
