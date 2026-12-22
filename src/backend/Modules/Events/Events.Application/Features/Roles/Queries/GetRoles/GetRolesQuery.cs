using VyatStat.Kernel.Application.Pagination;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Events.Application.Features.Roles.Queries.GetRoles;

/// <summary>Lists the roles of an event with their rights for its members, the built-in roles first.</summary>
/// <param name="EventId">The event id.</param>
/// <param name="Page">The page number, from 1.</param>
/// <param name="PageSize">The page size.</param>
public sealed record GetRolesQuery(Guid EventId, int Page, int PageSize)
    : ICommand<PagedResult<RoleSummary>>, IPagedQuery;
