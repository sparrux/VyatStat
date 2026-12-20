using FluentValidation;
using VyatStat.Identity.Domain.Users;

namespace VyatStat.Identity.Application.Users.RegisterUser;

// The invite code is not validated here: a missing code gets the same error as a wrong one (UserErrors.InviteInvalid).
sealed class RegisterUserCommandValidator : AbstractValidator<RegisterUserCommand>
{
    public RegisterUserCommandValidator()
    {
        RuleFor(command => command.Login)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithErrorCode("Identity.Login.Required")
            .MinimumLength(UserConstraints.LoginMinLength).WithErrorCode("Identity.Login.TooShort")
            .MaximumLength(UserConstraints.LoginMaxLength).WithErrorCode("Identity.Login.TooLong")
            .Must(login => login.All(UserConstraints.LoginAllowedCharacters.Contains))
            .WithErrorCode("Identity.Login.InvalidCharacters");

        RuleFor(command => command.Password)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithErrorCode("Identity.Password.Required")
            .MinimumLength(UserConstraints.PasswordMinLength).WithErrorCode("Identity.Password.TooShort")
            .MaximumLength(UserConstraints.PasswordMaxLength).WithErrorCode("Identity.Password.TooLong");

        // Each missing kind of character is its own error, so the form can show all of them at once.
        RuleFor(command => command.Password)
            .Must(password => password.Any(char.IsUpper)).WithErrorCode("Identity.Password.NoUppercase")
            .Must(password => password.Any(char.IsDigit)).WithErrorCode("Identity.Password.NoDigit")
            .Must(password => password.Any(IsSpecial)).WithErrorCode("Identity.Password.NoSpecialCharacter")
            .When(command => !string.IsNullOrEmpty(command.Password));

        RuleFor(command => command.Nickname)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithErrorCode("Identity.Nickname.Required")
            .MinimumLength(UserConstraints.NicknameMinLength).WithErrorCode("Identity.Nickname.TooShort")
            .MaximumLength(UserConstraints.NicknameMaxLength).WithErrorCode("Identity.Nickname.TooLong")
            .Must(nickname => nickname.All(UserConstraints.NicknameAllowedCharacters.Contains))
            .WithErrorCode("Identity.Nickname.InvalidCharacters")
            .Must(HasNoExtraSpaces).WithErrorCode("Identity.Nickname.ExtraSpaces");

        RuleFor(command => command.Email)
            .Cascade(CascadeMode.Stop)
            .MaximumLength(UserConstraints.EmailMaxLength).WithErrorCode("Identity.Email.TooLong")
            .EmailAddress().WithErrorCode("Identity.Email.Invalid")
            .When(command => !string.IsNullOrEmpty(command.Email));
    }

    // Anything but a letter or a digit, as ASP.NET Core Identity's RequireNonAlphanumeric counts it.
    static bool IsSpecial(char character) => !char.IsLetterOrDigit(character);

    static bool HasNoExtraSpaces(string nickname) =>
        !nickname.StartsWith(' ') && !nickname.EndsWith(' ') && !nickname.Contains("  ", StringComparison.Ordinal);
}
