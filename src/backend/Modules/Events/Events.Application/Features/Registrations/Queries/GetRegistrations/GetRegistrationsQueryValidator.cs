using FluentValidation;
using VyatStat.Kernel.Application.Pagination;

namespace VyatStat.Events.Application.Features.Registrations.Queries.GetRegistrations;

sealed class GetRegistrationsQueryValidator : AbstractValidator<GetRegistrationsQuery>
{
    public GetRegistrationsQueryValidator()
    {
        this.AddPagingRules();
    }
}
