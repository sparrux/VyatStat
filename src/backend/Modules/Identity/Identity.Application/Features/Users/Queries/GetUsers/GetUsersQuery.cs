using VyatStat.Kernel.Application.Pagination;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Identity.Application.Features.Users.Queries.GetUsers;

/// <summary>Finds users by a part of the nickname, ordered by the nickname.</summary>
/// <param name="Search">The part of the nickname in any letter case; every user if empty.</param>
/// <param name="Page">The page number, from 1.</param>
/// <param name="PageSize">The page size.</param>
public sealed record GetUsersQuery(string? Search, int Page, int PageSize)
    : ICommand<PagedResult<UserSummary>>, IPagedQuery;
