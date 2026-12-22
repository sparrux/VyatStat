namespace VyatStat.Kernel.Application.Pagination;

/// <summary>The direction of a list, the <c>sortOrder</c> parameter (API conventions).</summary>
public enum SortOrder
{
    /// <summary>The smallest value or the earliest date first.</summary>
    Asc,

    /// <summary>The largest value or the latest date first.</summary>
    Desc,
}
