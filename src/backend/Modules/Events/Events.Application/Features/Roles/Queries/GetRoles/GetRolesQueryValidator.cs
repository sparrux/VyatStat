using FluentValidation;
using VyatStat.Kernel.Application.Pagination;

namespace VyatStat.Events.Application.Features.Roles.Queries.GetRoles;

sealed class GetRolesQueryValidator : AbstractValidator<GetRolesQuery>
{
    public GetRolesQueryValidator()
    {
        this.AddPagingRules();
    }
}
