namespace VyatStat.Kernel.Application.Pagination;

/// <summary>Validation codes of the paging parameters, shared by every list. They are part of the API contract.</summary>
public static class PagingErrorCodes
{
    /// <summary>The page number is less than 1.</summary>
    public const string PageOutOfRange = "Common.Paging.PageOutOfRange";

    /// <summary>The page size is not between 1 and <see cref="Paging.MaxPageSize"/>.</summary>
    public const string PageSizeOutOfRange = "Common.Paging.PageSizeOutOfRange";
}
