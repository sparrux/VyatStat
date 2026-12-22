using ErrorOr;
using Microsoft.EntityFrameworkCore;
using VyatStat.Identity.Domain.Invites;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Identity.Application.Features.Invites.Commands.GenerateInviteCode;

sealed class GenerateInviteCodeCommandHandler(IIdentityDbContext context, TimeProvider timeProvider)
    : ICommandHandler<GenerateInviteCodeCommand, string>
{
    public async Task<ErrorOr<string>> Handle(GenerateInviteCodeCommand command, CancellationToken cancellationToken)
    {
        var invite = await context.RegistrationInvites.SingleOrDefaultAsync(cancellationToken);

        if (invite is null)
        {
            invite = RegistrationInvite.Create(timeProvider);
            context.RegistrationInvites.Add(invite);
        }
        else
        {
            invite.Regenerate(timeProvider);
        }

        var saved = await context.Save(cancellationToken);
        return saved.IsError ? saved.Errors : invite.Code;
    }
}
