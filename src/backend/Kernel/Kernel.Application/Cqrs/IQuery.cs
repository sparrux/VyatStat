namespace VyatStat.Kernel.Application.Cqrs;

/// <summary>
/// A query that reads data without changing state and returns a <typeparamref name="TResult"/> on success.
/// </summary>
/// <remarks>
/// Queries are <c>sealed record</c> types in the module's <c>Application</c> project. The result is a read model:
/// <c>&lt;Entity&gt;Details</c> for one object or a list of <c>&lt;Entity&gt;Summary</c>.
/// </remarks>
/// <typeparam name="TResult">The read model the handler returns.</typeparam>
public interface IQuery<TResult>;
