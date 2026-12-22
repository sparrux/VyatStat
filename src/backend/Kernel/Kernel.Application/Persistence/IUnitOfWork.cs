using ErrorOr;

namespace VyatStat.Kernel.Application.Persistence;

/// <summary>
/// Saves what a command has changed. The context interface of a module extends it and adds the sets of its aggregate
/// roots (ADR-027).
/// </summary>
public interface IUnitOfWork
{
    /// <summary>
    /// Saves every added, changed and removed entity, or saves nothing and returns
    /// <see cref="PersistenceErrors.ConcurrentChange"/> if another request changed one of them after it was loaded
    /// or has just added the same (ADR-026).
    /// </summary>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    /// <returns>Success or the error; any other failure of the database is an exception.</returns>
    Task<ErrorOr<Success>> Save(CancellationToken cancellationToken);
}
