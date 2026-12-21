using FluentValidation;
using VyatStat.Identity.Domain.Users;

namespace VyatStat.Identity.Application.Features.Users.Commands.RegisterUser;

// The invite code is not validated here: a missing code gets the same error as a wrong one (UserErrors.InviteInvalid).
sealed class RegisterUserCommandValidator : AbstractValidator<RegisterUserCommand>
{
    public RegisterUserCommandValidator()
    {
        RuleFor(command => command.Login)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithErrorCode(IdentityErrorCodes.Login.Required)
            .MinimumLength(UserConstraints.LoginMinLength).WithErrorCode(IdentityErrorCodes.Login.TooShort)
            .MaximumLength(UserConstraints.LoginMaxLength).WithErrorCode(IdentityErrorCodes.Login.TooLong)
            .Must(login => login.All(UserConstraints.LoginAllowedCharacters.Contains))
            .WithErrorCode(IdentityErrorCodes.Login.InvalidCharacters);

        this.AddPasswordRules(command => command.Password);
        this.AddNicknameRules(command => command.Nickname);

        RuleFor(command => command.Email)
            .Cascade(CascadeMode.Stop)
            .MaximumLength(UserConstraints.EmailMaxLength).WithErrorCode(IdentityErrorCodes.Email.TooLong)
            .EmailAddress().WithErrorCode(IdentityErrorCodes.Email.Invalid)
            .When(command => !string.IsNullOrEmpty(command.Email));
    }
}
