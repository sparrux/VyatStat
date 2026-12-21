using ErrorOr;
using VyatStat.Identity.Application.Features.Invites.Abstractions;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Identity.Application.Features.Invites.Queries.GetInviteCode;

sealed class GetInviteCodeQueryHandler(IRegistrationInvites invites) : ICommandHandler<GetInviteCodeQuery, string>
{
    public async Task<ErrorOr<string>> Handle(GetInviteCodeQuery query, CancellationToken cancellationToken)
    {
        var invite = await invites.Find(cancellationToken);
        return invite is null ? InviteErrors.NotGenerated : invite.Code;
    }
}
