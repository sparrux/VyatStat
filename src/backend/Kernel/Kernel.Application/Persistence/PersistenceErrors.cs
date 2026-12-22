using ErrorOr;

namespace VyatStat.Kernel.Application.Persistence;

/// <summary>Errors of saving changes, shared by every module.</summary>
public static class PersistenceErrors
{
    /// <summary>Another request changed the same data at the same time (ADR-026).</summary>
    public static readonly Error ConcurrentChange = Error.Conflict(
        code: PersistenceErrorCodes.ConcurrentChange,
        description: "Another request changed the same data at the same time.");
}
