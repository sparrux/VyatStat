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

        RuleFor(command => command.Password)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithErrorCode(IdentityErrorCodes.Password.Required)
            .MinimumLength(UserConstraints.PasswordMinLength).WithErrorCode(IdentityErrorCodes.Password.TooShort)
            .MaximumLength(UserConstraints.PasswordMaxLength).WithErrorCode(IdentityErrorCodes.Password.TooLong);

        // Each missing kind of character is its own error, so the form can show all of them at once.
        RuleFor(command => command.Password)
            .Must(password => password.Any(char.IsUpper)).WithErrorCode(IdentityErrorCodes.Password.NoUppercase)
            .Must(password => password.Any(char.IsDigit)).WithErrorCode(IdentityErrorCodes.Password.NoDigit)
            .Must(password => password.Any(IsSpecial)).WithErrorCode(IdentityErrorCodes.Password.NoSpecialCharacter)
            .When(command => !string.IsNullOrEmpty(command.Password));

        RuleFor(command => command.Nickname)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithErrorCode(IdentityErrorCodes.Nickname.Required)
            .MinimumLength(UserConstraints.NicknameMinLength).WithErrorCode(IdentityErrorCodes.Nickname.TooShort)
            .MaximumLength(UserConstraints.NicknameMaxLength).WithErrorCode(IdentityErrorCodes.Nickname.TooLong)
            .Must(nickname => nickname.All(UserConstraints.NicknameAllowedCharacters.Contains))
            .WithErrorCode(IdentityErrorCodes.Nickname.InvalidCharacters)
            .Must(HasNoExtraSpaces).WithErrorCode(IdentityErrorCodes.Nickname.ExtraSpaces);

        RuleFor(command => command.Email)
            .Cascade(CascadeMode.Stop)
            .MaximumLength(UserConstraints.EmailMaxLength).WithErrorCode(IdentityErrorCodes.Email.TooLong)
            .EmailAddress().WithErrorCode(IdentityErrorCodes.Email.Invalid)
            .When(command => !string.IsNullOrEmpty(command.Email));
    }

    // Anything but a letter or a digit, as ASP.NET Core Identity's RequireNonAlphanumeric counts it.
    static bool IsSpecial(char character) => !char.IsLetterOrDigit(character);

    static bool HasNoExtraSpaces(string nickname) =>
        !nickname.StartsWith(' ') && !nickname.EndsWith(' ') && !nickname.Contains("  ", StringComparison.Ordinal);
}
