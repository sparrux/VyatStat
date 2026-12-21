using ErrorOr;
using VyatStat.Identity.Application.Features.Sessions.Abstractions;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Identity.Application.Features.Sessions.Commands.LogInUser;

sealed class LogInUserCommandHandler(IUserSessions sessions) : ICommandHandler<LogInUserCommand>
{
    public Task<ErrorOr<Success>> Handle(LogInUserCommand command, CancellationToken cancellationToken) =>
        sessions.Start(command.Login, command.Password, cancellationToken);
}
