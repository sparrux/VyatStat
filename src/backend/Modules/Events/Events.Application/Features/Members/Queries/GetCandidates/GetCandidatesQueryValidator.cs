using FluentValidation;
using VyatStat.Kernel.Application.Pagination;

namespace VyatStat.Events.Application.Features.Members.Queries.GetCandidates;

sealed class GetCandidatesQueryValidator : AbstractValidator<GetCandidatesQuery>
{
    public GetCandidatesQueryValidator()
    {
        this.AddPagingRules();
    }
}
