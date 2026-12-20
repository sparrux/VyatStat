using ErrorOr;

namespace VyatStat.Kernel.Application.Cqrs;

/// <summary>
/// Handles a query of type <typeparamref name="TQuery"/> that returns a <typeparamref name="TResult"/>.
/// </summary>
/// <remarks>
/// Handlers resolved from DI are wrapped in the pipeline (ADR-010): logging and validation run before the handler.
/// </remarks>
/// <typeparam name="TQuery">The query type.</typeparam>
/// <typeparam name="TResult">The read model returned on success.</typeparam>
public interface IQueryHandler<in TQuery, TResult>
    where TQuery : IQuery<TResult>
{
    /// <summary>
    /// Executes the query.
    /// </summary>
    /// <param name="query">The query to execute.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    /// <returns>The read model on success, or the errors that prevented the query.</returns>
    Task<ErrorOr<TResult>> Handle(TQuery query, CancellationToken cancellationToken);
}
