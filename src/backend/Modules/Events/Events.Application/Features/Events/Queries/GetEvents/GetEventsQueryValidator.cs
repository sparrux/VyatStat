using FluentValidation;
using VyatStat.Events.Domain;
using VyatStat.Kernel.Application.Pagination;

namespace VyatStat.Events.Application.Features.Events.Queries.GetEvents;

sealed class GetEventsQueryValidator : AbstractValidator<GetEventsQuery>
{
    public GetEventsQueryValidator()
    {
        this.AddPagingRules();

        RuleFor(query => query.To)
            .GreaterThan(query => query.From).WithErrorCode(EventsErrorCodes.Period.EndsBeforeStart)
            .When(query => query.From is not null && query.To is not null);
    }
}
