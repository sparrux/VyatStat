using FluentValidation;

namespace VyatStat.Identity.Application.Features.Users.Commands.ChangePassword;

sealed class ChangePasswordCommandValidator : AbstractValidator<ChangePasswordCommand>
{
    public ChangePasswordCommandValidator()
    {
        // Only an empty one: any other current password is just a wrong one.
        RuleFor(command => command.CurrentPassword).NotEmpty().WithErrorCode(IdentityErrorCodes.Password.Required);

        this.AddPasswordRules(command => command.NewPassword);
    }
}
