using VyatStat.Identity.Application.Features.Users.Commands.RegisterUser;
using VyatStat.Identity.Application.Features.Users.Commands.ResetPassword;

namespace VyatStat.UnitTests.Identity;

public sealed class PasswordGeneratorTests
{
    [Fact]
    public void ManyPasswords_Generating_MeetPasswordRulesAndDiffer()
    {
        // Given
        var validator = new RegisterUserCommandValidator();
        var command = new RegisterUserCommand("code", "tester_1", Password: "", "Тестер", Email: null);

        // When
        var passwords = Enumerable.Range(0, 1000).Select(_ => PasswordGenerator.Generate()).ToList();

        // Then
        passwords.ShouldAllBe(password => password.Length == PasswordGenerator.Length);
        passwords.SelectMany(password => validator.Validate(command with { Password = password }).Errors).ShouldBeEmpty();
        passwords.ShouldBeUnique();
    }
}
