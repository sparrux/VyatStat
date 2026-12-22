using FluentValidation;
using VyatStat.Kernel.Application.Pagination;

namespace VyatStat.Events.Application.Features.Members.Queries.GetMembers;

sealed class GetMembersQueryValidator : AbstractValidator<GetMembersQuery>
{
    public GetMembersQueryValidator()
    {
        this.AddPagingRules();
    }
}
