using ErrorOr;
using VyatStat.Identity.Application.Features.Sessions.Abstractions;
using VyatStat.Identity.Application.Features.Users.Abstractions;
using VyatStat.Kernel.Application;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Identity.Application.Features.Users.Commands.ChangePassword;

sealed class ChangePasswordCommandHandler(
    ICurrentUser currentUser,
    IUserAccounts accounts,
    IUserSessions sessions
) : ICommandHandler<ChangePasswordCommand>
{
    public async Task<ErrorOr<Success>> Handle(ChangePasswordCommand command, CancellationToken cancellationToken)
    {
        var changed = await accounts.ChangePassword(
            currentUser.Id,
            command.CurrentPassword,
            command.NewPassword,
            cancellationToken);

        if (!changed.IsError)
        {
            // The change ends every session of the user, this one too, unless it is renewed.
            await sessions.Renew(currentUser.Id, cancellationToken);
        }

        return changed;
    }
}
