using ErrorOr;

namespace VyatStat.Kernel.Application.Pipeline.Commands;

/// <summary>
/// Handles a command or query of type <typeparamref name="TCommand"/> that returns a <typeparamref name="TResult"/>.
/// </summary>
/// <remarks>
/// Expected failures are returned as errors, not thrown (ADR-011). Handlers resolved from DI are wrapped in the
/// pipeline (ADR-010): logging and validation run before the handler, so it does not repeat them.
/// </remarks>
/// <typeparam name="TCommand">The command or query type.</typeparam>
/// <typeparam name="TResult">The value returned on success.</typeparam>
public interface ICommandHandler<in TCommand, TResult>
    where TCommand : ICommand<TResult>
{
    /// <summary>
    /// Executes the command or query.
    /// </summary>
    /// <param name="command">The command or query to execute.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    /// <returns>The result on success, or the errors that prevented it.</returns>
    Task<ErrorOr<TResult>> Handle(TCommand command, CancellationToken cancellationToken);
}

/// <summary>
/// Handles a command of type <typeparamref name="TCommand"/> that returns no data.
/// </summary>
/// <typeparam name="TCommand">The command type.</typeparam>
public interface ICommandHandler<in TCommand> : ICommandHandler<TCommand, Success>
    where TCommand : ICommand;
