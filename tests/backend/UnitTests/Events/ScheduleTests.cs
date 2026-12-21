using System.Globalization;
using VyatStat.Events.Domain.Events;

namespace VyatStat.UnitTests.Events;

public sealed class ScheduleTests
{
    [Fact]
    public void LocalTimesAndTimeZone_Creating_MomentsAreInUtc()
    {
        // When
        var schedule = Schedule.Create(Local("2027-01-10T18:00"), Local("2027-01-10T20:30"), "Europe/Moscow").Value;

        // Then
        schedule.StartsAt.ShouldBe(Utc("2027-01-10T15:00"));
        schedule.StartsAt.Offset.ShouldBe(TimeSpan.Zero);
        schedule.EndsAt.ShouldBe(Utc("2027-01-10T17:30"));
        schedule.TimeZoneId.ShouldBe("Europe/Moscow");
    }

    [Theory]
    [InlineData("")]
    [InlineData("Europe/Atlantis")]
    [InlineData("Russian Standard Time")]
    public void UnknownTimeZone_Creating_ReturnsTimeZoneUnknownError(string timeZoneId)
    {
        // When
        var result = Schedule.Create(Local("2027-01-10T18:00"), Local("2027-01-10T20:00"), timeZoneId);

        // Then
        result.Errors.ShouldHaveSingleItem().Code.ShouldBe("Events.Schedule.TimeZoneUnknown");
    }

    [Theory]
    [InlineData("2027-01-10T18:00")]
    [InlineData("2027-01-10T17:59")]
    public void EndNotAfterStart_Creating_ReturnsEndsBeforeStartError(string end)
    {
        // When
        var result = Schedule.Create(Local("2027-01-10T18:00"), Local(end), "Europe/Moscow");

        // Then
        result.Errors.ShouldHaveSingleItem().Code.ShouldBe("Events.Schedule.EndsBeforeStart");
    }

    // Berlin moves the clocks from 02:00 to 03:00 on 2027-03-28.
    [Fact]
    public void LocalTimesSkippedByDaylightSaving_Creating_ReturnsErrorForEach()
    {
        // When
        var result = Schedule.Create(Local("2027-03-28T02:15"), Local("2027-03-28T02:45"), "Europe/Berlin");

        // Then
        result.Errors.Select(error => error.Code)
            .ShouldBe(["Events.Schedule.StartsAtInvalid", "Events.Schedule.EndsAtInvalid"]);
    }

    // Berlin moves the clocks from 03:00 back to 02:00 on 2027-10-31: 02:30 is first at +02:00, then at +01:00.
    [Fact]
    public void LocalTimeRepeatedByDaylightSaving_Creating_TakesEarlierMoment()
    {
        // When
        var schedule = Schedule.Create(Local("2027-10-31T02:30"), Local("2027-10-31T05:00"), "Europe/Berlin").Value;

        // Then
        schedule.StartsAt.ShouldBe(Utc("2027-10-31T00:30"));
    }

    [Fact]
    public void TimeWithItsOwnOffset_Creating_ReturnsStartsAtInvalidError()
    {
        // Given
        var start = DateTime.SpecifyKind(Local("2027-01-10T18:00"), DateTimeKind.Utc);

        // When
        var result = Schedule.Create(start, Local("2027-01-10T20:00"), "Europe/Moscow");

        // Then
        result.Errors.ShouldHaveSingleItem().Code.ShouldBe("Events.Schedule.StartsAtInvalid");
    }

    [Fact]
    public void MomentsOutsideSupportedRange_Creating_ReturnsErrorsInsteadOfThrowing()
    {
        // When
        var tooEarly = Schedule.Create(DateTime.MinValue, Local("2027-01-10T20:00"), "Europe/Moscow");
        var tooLate = Schedule.Create(Local("2027-01-10T20:00"), DateTime.MaxValue, "America/New_York");

        // Then
        tooEarly.Errors.ShouldHaveSingleItem().Code.ShouldBe("Events.Schedule.StartsAtInvalid");
        tooLate.Errors.ShouldHaveSingleItem().Code.ShouldBe("Events.Schedule.EndsAtInvalid");
    }

    static DateTime Local(string value) => DateTime.Parse(value, CultureInfo.InvariantCulture);

    static DateTimeOffset Utc(string value) => new(Local(value), TimeSpan.Zero);
}
