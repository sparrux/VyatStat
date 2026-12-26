using ErrorOr;
using VyatStat.Identity.Application.Features.Users.Abstractions;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Identity.Application.Features.Users.Commands.ResetPassword;

sealed class ResetPasswordCommandHandler(IUserAccounts accounts) : ICommandHandler<ResetPasswordCommand, string>
{
    public async Task<ErrorOr<string>> Handle(ResetPasswordCommand command, CancellationToken cancellationToken)
    {
        var password = PasswordGenerator.Generate();
        var reset = await accounts.ResetPassword(command.Login, password, cancellationToken);
        return reset.IsError ? reset.Errors : password;
    }
}
