using VyatStat.Identity.Application.Features.Users.Commands.UpdateCurrentUser;

namespace VyatStat.UnitTests.Identity;

public sealed class UpdateCurrentUserCommandValidatorTests
{
    readonly UpdateCurrentUserCommandValidator _validator = new();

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
        var command = new UpdateCurrentUserCommand(nickname);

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
        var command = new UpdateCurrentUserCommand(nickname);

        // When
        var result = _validator.Validate(command);

        // Then
        result.Errors.ShouldBeEmpty();
    }
}
