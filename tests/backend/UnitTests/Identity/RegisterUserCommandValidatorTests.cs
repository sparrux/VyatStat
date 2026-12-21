using VyatStat.Identity.Application.Features.Users.Commands.RegisterUser;

namespace VyatStat.UnitTests.Identity;

public sealed class RegisterUserCommandValidatorTests
{
    static readonly RegisterUserCommand _valid = new(
        InviteCode: "code",
        Login: "tester_1",
        Password: "Secret1!",
        Nickname: "Тестер Ёж",
        Email: null);

    readonly RegisterUserCommandValidator _validator = new();

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("user@example.com")]
    public void ValidCommand_Validating_HasNoErrors(string? email)
    {
        // Given
        var command = _valid with { Email = email };

        // When
        var result = _validator.Validate(command);

        // Then
        result.Errors.ShouldBeEmpty();
    }

    [Fact]
    public void MissingInviteCode_Validating_HasNoErrors()
    {
        // Given: the handler answers a missing code like a wrong one
        var command = _valid with { InviteCode = string.Empty };

        // When
        var result = _validator.Validate(command);

        // Then
        result.Errors.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("", "Identity.Login.Required")]
    [InlineData("abcde", "Identity.Login.TooShort")]
    [InlineData("a234567890123456789012345678901234567890123456789012345678901234x", "Identity.Login.TooLong")]
    [InlineData("tester 1", "Identity.Login.InvalidCharacters")]
    [InlineData("тестер1", "Identity.Login.InvalidCharacters")]
    public void InvalidLogin_Validating_ReturnsLoginError(string login, string code)
    {
        // Given
        var command = _valid with { Login = login };

        // When
        var result = _validator.Validate(command);

        // Then
        result.Errors.ShouldHaveSingleItem().ErrorCode.ShouldBe(code);
    }

    [Theory]
    [InlineData("abc.DEF-123_xyz")]
    [InlineData("a23456")]
    public void LoginWithAllowedCharacters_Validating_HasNoErrors(string login)
    {
        // Given
        var command = _valid with { Login = login };

        // When
        var result = _validator.Validate(command);

        // Then
        result.Errors.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("secret1!", "Identity.Password.NoUppercase")]
    [InlineData("Secret!!", "Identity.Password.NoDigit")]
    [InlineData("Secret11", "Identity.Password.NoSpecialCharacter")]
    [InlineData("Se1!", "Identity.Password.TooShort")]
    public void InvalidPassword_Validating_ReturnsPasswordError(string password, string code)
    {
        // Given
        var command = _valid with { Password = password };

        // When
        var result = _validator.Validate(command);

        // Then
        result.Errors.ShouldHaveSingleItem().ErrorCode.ShouldBe(code);
    }

    [Fact]
    public void PasswordMissingEveryKindOfCharacter_Validating_ReturnsEveryError()
    {
        // Given
        var command = _valid with { Password = "secret" };

        // When
        var result = _validator.Validate(command);

        // Then
        result.Errors.Select(error => error.ErrorCode).ShouldBe(
            ["Identity.Password.NoUppercase", "Identity.Password.NoDigit", "Identity.Password.NoSpecialCharacter"],
            ignoreOrder: true);
    }

    [Fact]
    public void PasswordWithCyrillicUppercase_Validating_HasNoErrors()
    {
        // Given
        var command = _valid with { Password = "пароль1!П" };

        // When
        var result = _validator.Validate(command);

        // Then
        result.Errors.ShouldBeEmpty();
    }

    [Fact]
    public void TooLongPassword_Validating_ReturnsTooLongError()
    {
        // Given
        var command = _valid with { Password = "S1!" + new string('a', 62) };

        // When
        var result = _validator.Validate(command);

        // Then
        result.Errors.ShouldHaveSingleItem().ErrorCode.ShouldBe("Identity.Password.TooLong");
    }

    [Theory]
    [InlineData("", "Identity.Nickname.Required")]
    [InlineData("a", "Identity.Nickname.TooShort")]
    [InlineData("1234567890123456789012345", "Identity.Nickname.TooLong")]
    [InlineData("Ёж 🦔", "Identity.Nickname.InvalidCharacters")]
    [InlineData("Ёж★", "Identity.Nickname.InvalidCharacters")]
    [InlineData(" Ёж", "Identity.Nickname.ExtraSpaces")]
    [InlineData("Ёж ", "Identity.Nickname.ExtraSpaces")]
    [InlineData("Ёж  Ёж", "Identity.Nickname.ExtraSpaces")]
    public void InvalidNickname_Validating_ReturnsNicknameError(string nickname, string code)
    {
        // Given
        var command = _valid with { Nickname = nickname };

        // When
        var result = _validator.Validate(command);

        // Then
        result.Errors.ShouldHaveSingleItem().ErrorCode.ShouldBe(code);
    }

    [Theory]
    [InlineData("Ёж")]
    [InlineData("Ivan_Petrov-2.0")]
    [InlineData("Иван Петров")]
    public void NicknameWithAllowedCharacters_Validating_HasNoErrors(string nickname)
    {
        // Given
        var command = _valid with { Nickname = nickname };

        // When
        var result = _validator.Validate(command);

        // Then
        result.Errors.ShouldBeEmpty();
    }

    [Fact]
    public void InvalidEmail_Validating_ReturnsEmailError()
    {
        // Given
        var command = _valid with { Email = "not-an-email" };

        // When
        var result = _validator.Validate(command);

        // Then
        result.Errors.ShouldHaveSingleItem().ErrorCode.ShouldBe("Identity.Email.Invalid");
    }
}
