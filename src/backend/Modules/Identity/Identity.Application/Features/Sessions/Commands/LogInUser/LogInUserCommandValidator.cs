using FluentValidation;

namespace VyatStat.Identity.Application.Features.Sessions.Commands.LogInUser;

// Only empty fields: any other login or password is just a wrong one.
sealed class LogInUserCommandValidator : AbstractValidator<LogInUserCommand>
{
    public LogInUserCommandValidator()
    {
        RuleFor(command => command.Login).NotEmpty().WithErrorCode(IdentityErrorCodes.Login.Required);
        RuleFor(command => command.Password).NotEmpty().WithErrorCode(IdentityErrorCodes.Password.Required);
    }
}
