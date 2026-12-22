using VyatStat.Events.Application.Features.Events.Queries.GetEvents;
using VyatStat.Kernel.Application.Pagination;

namespace VyatStat.UnitTests.Events;

public sealed class GetEventsQueryValidatorTests
{
    static readonly DateTimeOffset _from = new(2027, 1, 10, 12, 0, 0, TimeSpan.Zero);

    static readonly GetEventsQuery _valid = new(
        null, null, null, null, EventSortBy.StartsAt, SortOrder.Desc, Paging.DefaultPage, Paging.DefaultPageSize);

    readonly GetEventsQueryValidator _validator = new();

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void OpenOrOrderedPeriod_Validating_HasNoErrors(bool hasFrom, bool hasTo)
    {
        // Given
        var query = _valid with { From = hasFrom ? _from : null, To = hasTo ? _from.AddTicks(1) : null };

        // When
        var result = _validator.Validate(query);

        // Then
        result.Errors.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void PeriodEndingNotAfterStart_Validating_ReturnsToError(int hours)
    {
        // Given
        var query = _valid with { From = _from, To = _from.AddHours(hours) };

        // When
        var result = _validator.Validate(query);

        // Then
        var error = result.Errors.ShouldHaveSingleItem();
        (error.PropertyName, error.ErrorCode).ShouldBe(("To", "Events.Period.EndsBeforeStart"));
    }
}
