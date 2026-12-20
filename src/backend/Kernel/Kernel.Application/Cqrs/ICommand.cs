using ErrorOr;

namespace VyatStat.Kernel.Application.Cqrs;

/// <summary>
/// A command that changes state and returns a <typeparamref name="TResult"/> on success.
/// </summary>
/// <remarks>
/// Commands are <c>sealed record</c> types in the module's <c>Application</c> project, next to their handler and
/// validator. A command that returns no data implements <see cref="ICommand"/>.
/// </remarks>
/// <typeparam name="TResult">The value the handler returns on success, for example the id of a created entity.</typeparam>
public interface ICommand<TResult>;

/// <summary>
/// A command that changes state and returns no data: its handler returns <see cref="Success"/>.
/// </summary>
public interface ICommand : ICommand<Success>;
