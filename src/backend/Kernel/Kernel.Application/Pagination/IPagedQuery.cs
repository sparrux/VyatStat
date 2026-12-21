namespace VyatStat.Kernel.Application.Pagination;

/// <summary>
/// A query that returns one page of a list (API conventions, "Списки и пагинация"). Its validator calls
/// <see cref="PagedQueryValidation.AddPagingRules{TQuery}"/>.
/// </summary>
public interface IPagedQuery
{
    /// <summary>The page number, from 1.</summary>
    int Page { get; }

    /// <summary>The number of items on a page, from 1 to <see cref="Paging.MaxPageSize"/>.</summary>
    int PageSize { get; }
}
