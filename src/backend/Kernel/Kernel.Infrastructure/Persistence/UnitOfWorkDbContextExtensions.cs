using ErrorOr;
using Microsoft.EntityFrameworkCore;
using VyatStat.Kernel.Application.Persistence;

namespace VyatStat.Kernel.Infrastructure.Persistence;

/// <summary>The implementation of <see cref="IUnitOfWork"/> for a module context.</summary>
public static class UnitOfWorkDbContextExtensions
{
    /// <summary>
    /// Saves the changes and turns a concurrency conflict into <see cref="PersistenceErrors.ConcurrentChange"/>.
    /// </summary>
    /// <remarks>
    /// <see cref="ModuleDbContext"/> calls it in <see cref="IUnitOfWork.Save"/>; a context that cannot derive from it
    /// does the same.
    /// </remarks>
    /// <param name="context">The module context.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    /// <returns>Success or the error.</returns>
    public static async Task<ErrorOr<Success>> SaveUnitOfWorkAsync(
        this DbContext context,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        try
        {
            await context.SaveChangesAsync(cancellationToken);
            return Result.Success;
        }
        catch (DbUpdateConcurrencyException)
        {
            return PersistenceErrors.ConcurrentChange;
        }
    }
}
