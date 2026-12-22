using VyatStat.Kernel.Application.Pagination;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Events.Application.Features.Events.Queries.GetEvents;

/// <summary>Lists the events the signed-in user can see.</summary>
/// <param name="Involvement">
/// Only the events the user has to do with; if null, every visible event except for drafts.
/// </param>
/// <param name="Search">A part of the name in any letter case; every event if empty.</param>
/// <param name="From">Only the events that end after this moment.</param>
/// <param name="To">Only the events that start before this moment.</param>
/// <param name="SortBy">The date to sort by.</param>
/// <param name="SortOrder">The direction.</param>
/// <param name="Page">The page number, from 1.</param>
/// <param name="PageSize">The page size.</param>
public sealed record GetEventsQuery(
    EventInvolvement? Involvement,
    string? Search,
    DateTimeOffset? From,
    DateTimeOffset? To,
    EventSortBy SortBy,
    SortOrder SortOrder,
    int Page,
    int PageSize) : ICommand<PagedResult<EventSummary>>, IPagedQuery;

/// <summary>What the user has to do with an event: the two lists of "my events".</summary>
public enum EventInvolvement
{
    /// <summary>The user is a member. The only list with drafts.</summary>
    Member,

    /// <summary>The user has a pending application.</summary>
    Applied,
}

/// <summary>The date the events are sorted by.</summary>
public enum EventSortBy
{
    /// <summary>The start of the event.</summary>
    StartsAt,

    /// <summary>When the event was created.</summary>
    CreatedAt,
}
