using VyatStat.Kernel.Application.Pagination;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Events.Application.Features.Members.Queries.GetCandidates;

/// <summary>
/// Finds users to add to an event by a part of the nickname, ordered by the nickname, for those who may add members.
/// </summary>
/// <param name="EventId">The event id.</param>
/// <param name="Search">The part of the nickname in any letter case; every user if empty.</param>
/// <param name="Page">The page number, from 1.</param>
/// <param name="PageSize">The page size.</param>
public sealed record GetCandidatesQuery(Guid EventId, string? Search, int Page, int PageSize)
    : ICommand<PagedResult<CandidateSummary>>, IPagedQuery;
