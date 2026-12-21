using Microsoft.EntityFrameworkCore;
using VyatStat.Kernel.Application.Pagination;

namespace VyatStat.Kernel.Infrastructure.Persistence;

/// <summary>Reads one page of a query.</summary>
public static class PagingQueryableExtensions
{
    /// <summary>
    /// Counts the rows of <paramref name="source"/> and reads the requested page.
    /// </summary>
    /// <typeparam name="TItem">The read model of an item.</typeparam>
    /// <param name="source">The filtered query with a stable order: the last sort key is the id.</param>
    /// <param name="paging">The validated paging parameters.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    /// <returns>The page; empty when it is past the end of the list.</returns>
    public static async Task<PagedResult<TItem>> ToPagedResultAsync<TItem>(
        this IQueryable<TItem> source,
        IPagedQuery paging,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(paging);

        var totalCount = await source.CountAsync(cancellationToken);

        // In long: a huge page number would overflow int and become a negative OFFSET.
        var offset = (paging.Page - 1L) * paging.PageSize;
        var items = offset < totalCount
            ? await source.Skip((int)offset).Take(paging.PageSize).ToListAsync(cancellationToken)
            : [];

        return new PagedResult<TItem>(items, paging.Page, paging.PageSize, totalCount);
    }
}
