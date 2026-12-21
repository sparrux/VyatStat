namespace VyatStat.Kernel.Application.Pagination;

/// <summary>One page of a list, as the API returns it.</summary>
/// <typeparam name="TItem">The read model of an item.</typeparam>
/// <param name="Items">The items of the page; empty when the page is past the end of the list.</param>
/// <param name="Page">The page number, from 1.</param>
/// <param name="PageSize">The requested page size.</param>
/// <param name="TotalCount">The number of items on all pages.</param>
public sealed record PagedResult<TItem>(IReadOnlyList<TItem> Items, int Page, int PageSize, int TotalCount);
