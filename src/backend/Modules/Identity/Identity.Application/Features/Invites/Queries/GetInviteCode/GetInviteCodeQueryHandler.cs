using ErrorOr;
using Microsoft.EntityFrameworkCore;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Identity.Application.Features.Invites.Queries.GetInviteCode;

sealed class GetInviteCodeQueryHandler(IIdentityDbContext context) : ICommandHandler<GetInviteCodeQuery, string>
{
    public async Task<ErrorOr<string>> Handle(GetInviteCodeQuery query, CancellationToken cancellationToken)
    {
        var invite = await context.RegistrationInvites
            .AsNoTracking()
            .SingleOrDefaultAsync(cancellationToken);
        return invite is null ? InviteErrors.NotGenerated : invite.Code;
    }
}
