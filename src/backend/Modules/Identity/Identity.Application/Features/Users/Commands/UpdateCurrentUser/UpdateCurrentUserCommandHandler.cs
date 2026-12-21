using ErrorOr;
using VyatStat.Identity.Application.Features.Users.Abstractions;
using VyatStat.Kernel.Application;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Identity.Application.Features.Users.Commands.UpdateCurrentUser;

sealed class UpdateCurrentUserCommandHandler(ICurrentUser currentUser, IUserAccounts accounts)
    : ICommandHandler<UpdateCurrentUserCommand>
{
    public async Task<ErrorOr<Success>> Handle(UpdateCurrentUserCommand command, CancellationToken cancellationToken)
    {
        await accounts.ChangeNickname(currentUser.Id, command.Nickname, cancellationToken);
        return Result.Success;
    }
}
