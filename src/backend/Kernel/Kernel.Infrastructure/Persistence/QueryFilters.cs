namespace VyatStat.Kernel.Infrastructure.Persistence;

/// <summary>
/// Names of the query filters the Kernel conventions add to the model.
/// </summary>
public static class QueryFilters
{
    /// <summary>
    /// Hides soft-deleted rows of every <c>ISoftDeletable</c> entity (ADR-018). A query that needs deleted rows turns
    /// it off explicitly: <c>IgnoreQueryFilters([QueryFilters.SoftDelete])</c>.
    /// </summary>
    public const string SoftDelete = "SoftDelete";
}
