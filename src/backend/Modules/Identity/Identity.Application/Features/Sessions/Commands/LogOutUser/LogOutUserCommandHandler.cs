using ErrorOr;
using VyatStat.Identity.Application.Features.Sessions.Abstractions;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Identity.Application.Features.Sessions.Commands.LogOutUser;

sealed class LogOutUserCommandHandler(IUserSessions sessions) : ICommandHandler<LogOutUserCommand>
{
    public async Task<ErrorOr<Success>> Handle(LogOutUserCommand command, CancellationToken cancellationToken)
    {
        await sessions.End(cancellationToken);
        return Result.Success;
    }
}
