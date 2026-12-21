using ErrorOr;
using VyatStat.Identity.Application.Features.Invites.Abstractions;
using VyatStat.Identity.Domain.Invites;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Identity.Application.Features.Invites.Commands.GenerateInviteCode;

sealed class GenerateInviteCodeCommandHandler(IRegistrationInvites invites, TimeProvider timeProvider)
    : ICommandHandler<GenerateInviteCodeCommand, string>
{
    public async Task<ErrorOr<string>> Handle(GenerateInviteCodeCommand command, CancellationToken cancellationToken)
    {
        var invite = await invites.Find(cancellationToken);

        if (invite is null)
        {
            invite = RegistrationInvite.Create(timeProvider);
            invites.Add(invite);
        }
        else
        {
            invite.Regenerate(timeProvider);
        }

        await invites.Save(cancellationToken);

        return invite.Code;
    }
}
