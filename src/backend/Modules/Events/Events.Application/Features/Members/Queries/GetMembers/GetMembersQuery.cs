using VyatStat.Kernel.Application.Pagination;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Events.Application.Features.Members.Queries.GetMembers;

/// <summary>
/// Lists the members of an event for everyone who sees the event: the creator, the organizers, those with custom roles,
/// the participants; the earliest first among the equal ones.
/// </summary>
/// <param name="EventId">The event id.</param>
/// <param name="Page">The page number, from 1.</param>
/// <param name="PageSize">The page size.</param>
public sealed record GetMembersQuery(Guid EventId, int Page, int PageSize)
    : ICommand<PagedResult<MemberSummary>>, IPagedQuery;
