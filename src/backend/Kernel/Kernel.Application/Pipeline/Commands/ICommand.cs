using ErrorOr;

namespace VyatStat.Kernel.Application.Pipeline.Commands;

/// <summary>
/// A request to the module's application layer that returns a <typeparamref name="TResult"/> on success: a command
/// that changes state or a query that only reads.
/// </summary>
/// <remarks>
/// <para>
/// Commands and queries share one interface and one pipeline (ADR-010). They differ by name and by what the handler
/// does: a command (<c>PublishEventCommand</c>) loads an aggregate and saves it, a query (<c>GetEventQuery</c>) reads
/// with <c>AsNoTracking()</c> into a read model.
/// </para>
/// <para>
/// Requests are <c>sealed record</c> types in the module's <c>Application</c> project, next to their handler and
/// validator. A request that returns no data implements <see cref="ICommand"/>.
/// </para>
/// </remarks>
/// <typeparam name="TResult">
/// The value the handler returns on success: an id, a read model or <see cref="Success"/>.
/// </typeparam>
public interface ICommand<TResult>;

/// <summary>
/// A command that returns no data: its handler returns <see cref="Success"/>.
/// </summary>
public interface ICommand : ICommand<Success>;
