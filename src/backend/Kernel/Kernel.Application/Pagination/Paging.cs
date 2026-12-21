namespace VyatStat.Kernel.Application.Pagination;

/// <summary>Defaults and limits of the paging parameters (API conventions).</summary>
public static class Paging
{
    /// <summary>The page returned when the request names none.</summary>
    public const int DefaultPage = 1;

    /// <summary>The page size used when the request names none.</summary>
    public const int DefaultPageSize = 20;

    /// <summary>The largest page size a request may ask for.</summary>
    public const int MaxPageSize = 100;
}
