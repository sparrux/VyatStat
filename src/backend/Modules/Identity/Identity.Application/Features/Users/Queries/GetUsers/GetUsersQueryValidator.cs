using FluentValidation;
using VyatStat.Kernel.Application.Pagination;

namespace VyatStat.Identity.Application.Features.Users.Queries.GetUsers;

sealed class GetUsersQueryValidator : AbstractValidator<GetUsersQuery>
{
    public GetUsersQueryValidator()
    {
        this.AddPagingRules();
    }
}
