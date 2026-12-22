namespace VyatStat.Kernel.Application.Persistence;

/// <summary>Error codes of saving changes, shared by every module. They are part of the API contract.</summary>
public static class PersistenceErrorCodes
{
    /// <summary>Another request changed the same data at the same time.</summary>
    public const string ConcurrentChange = "Common.ConcurrentChange";
}
