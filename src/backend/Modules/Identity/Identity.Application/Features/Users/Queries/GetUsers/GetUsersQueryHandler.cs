using ErrorOr;
using VyatStat.Identity.Application.Features.Users.Abstractions;
using VyatStat.Kernel.Application.Pagination;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Identity.Application.Features.Users.Queries.GetUsers;

sealed class GetUsersQueryHandler(IUserAccounts accounts) : ICommandHandler<GetUsersQuery, PagedResult<UserSummary>>
{
    public async Task<ErrorOr<PagedResult<UserSummary>>> Handle(
        GetUsersQuery query,
        CancellationToken cancellationToken) =>
        await accounts.Find(query.Search, query, cancellationToken);
}
