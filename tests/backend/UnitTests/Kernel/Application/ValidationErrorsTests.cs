using ErrorOr;
using FluentValidation;
using VyatStat.Kernel.Application.Pipeline;
using VyatStat.Kernel.Application.Pipeline.Validation;

namespace VyatStat.UnitTests.Kernel.Application;

public sealed class ValidationErrorsTests
{
    [Theory]
    [InlineData("Login", "login")]
    [InlineData("Schedule.EndsAt", "schedule.endsAt")]
    [InlineData("Roles[0].Name", "roles[0].name")]
    [InlineData("", "")]
    [InlineData(null, "")]
    public void PropertyName_ConvertingToFieldPath_ReturnsCamelCasePath(string? propertyName, string expected)
    {
        var fieldPath = ValidationErrors.ToFieldPath(propertyName);

        fieldPath.ShouldBe(expected);
    }

    [Fact]
    public async Task FailedLengthRule_Validating_ReturnsValidationErrorWithRuleCodeAndField()
    {
        var request = new SignUp(Password: "abc", Schedule: new Period(1));

        var errors = await ValidationErrors.ValidateAsync(
            request,
            [new SignUpValidator()],
            TestContext.Current.CancellationToken);

        var error = errors.ShouldHaveSingleItem();
        error.Type.ShouldBe(ErrorType.Validation);
        error.Code.ShouldBe("Identity.Password.TooShort");
        error.Metadata.ShouldNotBeNull();
        error.Metadata[ErrorMetadataKeys.Field].ShouldBe("password");
        error.Metadata["minLength"].ShouldBe(6);
    }

    [Fact]
    public async Task FailedLengthRule_Validating_ParamsDoNotRevealTheValue()
    {
        var request = new SignUp(Password: "abc", Schedule: new Period(1));

        var errors = await ValidationErrors.ValidateAsync(
            request,
            [new SignUpValidator()],
            TestContext.Current.CancellationToken);

        var metadata = errors.ShouldHaveSingleItem().Metadata.ShouldNotBeNull();
        metadata.Keys.ShouldNotContain("propertyValue");
        metadata.Keys.ShouldNotContain("propertyName");
        metadata.Keys.ShouldNotContain("propertyPath");
        metadata.Keys.ShouldNotContain("totalLength");
        metadata.Values.ShouldNotContain("abc");
    }

    [Fact]
    public async Task FailedNestedRule_Validating_FieldIsCamelCasePath()
    {
        var request = new SignUp(Password: "abcdef", Schedule: new Period(-1));

        var errors = await ValidationErrors.ValidateAsync(
            request,
            [new SignUpValidator()],
            TestContext.Current.CancellationToken);

        errors.ShouldHaveSingleItem().Metadata.ShouldNotBeNull()[ErrorMetadataKeys.Field].ShouldBe("schedule.hours");
    }

    [Fact]
    public async Task SeveralValidatorsWithFailures_Validating_ReturnsAllFailuresInOrder()
    {
        var request = new SignUp(Password: "abc", Schedule: new Period(-1));

        var errors = await ValidationErrors.ValidateAsync(
            request,
            [new SignUpValidator(), new SecondSignUpValidator()],
            TestContext.Current.CancellationToken);

        errors.Select(error => error.Code).ShouldBe(
            ["Identity.Password.TooShort", "Events.Period.NotPositive", "Identity.Password.NotStrong"]);
    }

    [Fact]
    public async Task ValidRequest_Validating_ReturnsNoErrors()
    {
        var request = new SignUp(Password: "abcdef1!", Schedule: new Period(1));

        var errors = await ValidationErrors.ValidateAsync(
            request,
            [new SignUpValidator(), new SecondSignUpValidator()],
            TestContext.Current.CancellationToken);

        errors.ShouldBeEmpty();
    }

    sealed record Period(int Hours);

    sealed record SignUp(string Password, Period Schedule);

    // Passed to ValidationErrors directly. AddHandlers in other tests registers them too, but no handler uses SignUp.
    sealed class SignUpValidator : AbstractValidator<SignUp>
    {
        public SignUpValidator()
        {
            RuleFor(request => request.Password).MinimumLength(6).WithErrorCode("Identity.Password.TooShort");
            RuleFor(request => request.Schedule.Hours).GreaterThan(0).WithErrorCode("Events.Period.NotPositive");
        }
    }

    sealed class SecondSignUpValidator : AbstractValidator<SignUp>
    {
        public SecondSignUpValidator()
        {
            RuleFor(request => request.Password).Must(password => password.Contains('!'))
                .WithErrorCode("Identity.Password.NotStrong");
        }
    }
}
