using ErrorOr;
using Microsoft.EntityFrameworkCore;
using VyatStat.Identity.Application.Features.Sessions.Abstractions;
using VyatStat.Identity.Application.Features.Users.Abstractions;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Identity.Application.Features.Users.Commands.RegisterUser;

sealed class RegisterUserCommandHandler(
    IIdentityDbContext context,
    IUserAccounts accounts,
    IUserSessions sessions
) : ICommandHandler<RegisterUserCommand, Guid>
{
    public async Task<ErrorOr<Guid>> Handle(RegisterUserCommand command, CancellationToken cancellationToken)
    {
        // The invite goes first: without a valid code nobody learns whether a login is taken.
        var invite = await context.RegistrationInvites
            .AsNoTracking()
            .SingleOrDefaultAsync(cancellationToken);

        if (invite is null || !invite.Accepts(command.InviteCode))
        {
            return UserErrors.InviteInvalid;
        }

        // An empty email from a form field means no email.
        var email = string.IsNullOrEmpty(command.Email) ? null : command.Email;
        var user = new NewUser(command.Login, command.Nickname, email);
        var created = await accounts.Create(user, command.Password, cancellationToken);

        if (!created.IsError)
        {
            await sessions.Start(created.Value, cancellationToken);
        }

        return created;
    }
}
