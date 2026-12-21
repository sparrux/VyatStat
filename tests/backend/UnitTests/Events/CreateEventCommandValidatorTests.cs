using VyatStat.Events.Application.Features.Events;
using VyatStat.Events.Application.Features.Events.Commands.CreateEvent;
using VyatStat.Events.Domain.Events;

namespace VyatStat.UnitTests.Events;

// UpdateEventCommandValidator has the same rules.
public sealed class CreateEventCommandValidatorTests
{
    static readonly DateTime _start = new(2027, 1, 10, 18, 0, 0);

    static readonly CreateEventCommand _valid = new(
        "Hike",
        "",
        new LocalSchedule(_start, _start.AddHours(2), "Europe/Moscow"),
        EventPrivacy.Public,
        EventRegistrationPolicy.Manual);

    readonly CreateEventCommandValidator _validator = new();

    [Theory]
    [InlineData(3, 0)]
    [InlineData(100, 10_000)]
    public void LengthsAtLimits_Validating_HasNoErrors(int nameLength, int descriptionLength)
    {
        // Given
        var command = _valid with
        {
            Name = new string('n', nameLength),
            Description = new string('d', descriptionLength),
        };

        // When
        var result = _validator.Validate(command);

        // Then
        result.Errors.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(null, "Events.Name.Required")]
    [InlineData("   ", "Events.Name.Required")]
    [InlineData("ab", "Events.Name.TooShort")]
    public void InvalidName_Validating_ReturnsNameError(string? name, string code)
    {
        // Given
        var command = _valid with { Name = name! };

        // When
        var result = _validator.Validate(command);

        // Then
        result.Errors.ShouldHaveSingleItem().ErrorCode.ShouldBe(code);
    }

    [Fact]
    public void TooLongTexts_Validating_ReturnsBothErrors()
    {
        // Given
        var command = _valid with { Name = new string('n', 101), Description = new string('d', 10_001) };

        // When
        var result = _validator.Validate(command);

        // Then
        result.Errors.Select(error => error.ErrorCode).ShouldBe(["Events.Name.TooLong", "Events.Description.TooLong"]);
    }

    [Theory]
    [InlineData("Mars/Phobos", 2, "Schedule.TimeZoneId", "Events.Schedule.TimeZoneUnknown")]
    [InlineData("", 2, "Schedule.TimeZoneId", "Events.Schedule.TimeZoneUnknown")]
    [InlineData(null, 2, "Schedule.TimeZoneId", "Events.Schedule.TimeZoneUnknown")]
    [InlineData("Europe/Moscow", 0, "Schedule.EndsAt", "Events.Schedule.EndsBeforeStart")]
    public void InvalidSchedule_Validating_ReturnsErrorOfField(string? timeZoneId, int hours, string field, string code)
    {
        // Given
        var command = _valid with { Schedule = new LocalSchedule(_start, _start.AddHours(hours), timeZoneId!) };

        // When
        var result = _validator.Validate(command);

        // Then
        var error = result.Errors.ShouldHaveSingleItem();
        error.PropertyName.ShouldBe(field);
        error.ErrorCode.ShouldBe(code);
    }

    [Fact]
    public void TimesWithOffset_Validating_ReturnsErrorOfEachField()
    {
        // Given
        var start = DateTime.SpecifyKind(_start, DateTimeKind.Utc);
        var command = _valid with { Schedule = new LocalSchedule(start, start.AddHours(2), "Europe/Moscow") };

        // When
        var result = _validator.Validate(command);

        // Then
        result.Errors.Select(error => (error.PropertyName, error.ErrorCode)).ShouldBe(
        [
            ("Schedule.StartsAt", "Events.Schedule.StartsAtInvalid"),
            ("Schedule.EndsAt", "Events.Schedule.EndsAtInvalid"),
        ]);
    }

    [Fact]
    public void MissingSchedule_Validating_ReturnsScheduleRequired()
    {
        // Given
        var command = _valid with { Schedule = null! };

        // When
        var result = _validator.Validate(command);

        // Then
        result.Errors.ShouldHaveSingleItem().ErrorCode.ShouldBe("Events.Schedule.Required");
    }
}
