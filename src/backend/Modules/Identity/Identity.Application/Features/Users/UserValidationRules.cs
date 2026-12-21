using System.Linq.Expressions;
using FluentValidation;
using VyatStat.Identity.Domain.Users;

namespace VyatStat.Identity.Application.Features.Users;

// Rules of the user's data shared by the registration and the profile (USE_CASES).
static class UserValidationRules
{
    public static void AddPasswordRules<TCommand>(
        this AbstractValidator<TCommand> validator,
        Expression<Func<TCommand, string>> password)
    {
        validator.RuleFor(password)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithErrorCode(IdentityErrorCodes.Password.Required)
            .MinimumLength(UserConstraints.PasswordMinLength).WithErrorCode(IdentityErrorCodes.Password.TooShort)
            .MaximumLength(UserConstraints.PasswordMaxLength).WithErrorCode(IdentityErrorCodes.Password.TooLong);

        // Each missing kind of character is its own error, so the form can show all of them at once.
        validator.RuleFor(password)
            .Must(value => IsEmptyOrHas(value, char.IsUpper)).WithErrorCode(IdentityErrorCodes.Password.NoUppercase)
            .Must(value => IsEmptyOrHas(value, char.IsDigit)).WithErrorCode(IdentityErrorCodes.Password.NoDigit)
            .Must(value => IsEmptyOrHas(value, IsSpecial))
            .WithErrorCode(IdentityErrorCodes.Password.NoSpecialCharacter);
    }

    public static void AddNicknameRules<TCommand>(
        this AbstractValidator<TCommand> validator,
        Expression<Func<TCommand, string>> nickname) =>
        validator.RuleFor(nickname)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithErrorCode(IdentityErrorCodes.Nickname.Required)
            .MinimumLength(UserConstraints.NicknameMinLength).WithErrorCode(IdentityErrorCodes.Nickname.TooShort)
            .MaximumLength(UserConstraints.NicknameMaxLength).WithErrorCode(IdentityErrorCodes.Nickname.TooLong)
            .Must(value => value.All(UserConstraints.NicknameAllowedCharacters.Contains))
            .WithErrorCode(IdentityErrorCodes.Nickname.InvalidCharacters)
            .Must(HasNoExtraSpaces).WithErrorCode(IdentityErrorCodes.Nickname.ExtraSpaces);

    // An empty password has only the Required error.
    static bool IsEmptyOrHas(string password, Func<char, bool> kind) =>
        string.IsNullOrEmpty(password) || password.Any(kind);

    // Anything but a letter or a digit, as ASP.NET Core Identity's RequireNonAlphanumeric counts it.
    static bool IsSpecial(char character) => !char.IsLetterOrDigit(character);

    static bool HasNoExtraSpaces(string nickname) =>
        !nickname.StartsWith(' ') && !nickname.EndsWith(' ') && !nickname.Contains("  ", StringComparison.Ordinal);
}
