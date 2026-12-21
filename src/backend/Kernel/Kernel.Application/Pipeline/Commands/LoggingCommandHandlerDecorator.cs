using ErrorOr;
using Microsoft.Extensions.Logging;

namespace VyatStat.Kernel.Application.Pipeline.Commands;

// Outermost pipeline step: logs the outcome and duration of a command or query.
// Only the type name is logged, never the contents: commands may carry passwords and invite codes.
// The log category is the command type, so logs can be filtered by module.
sealed class LoggingCommandHandlerDecorator<TCommand, TResult>(
    ICommandHandler<TCommand, TResult> inner,
    ILogger<TCommand> logger,
    TimeProvider timeProvider
) : ICommandHandler<TCommand, TResult>
    where TCommand : ICommand<TResult>
{
    public async Task<ErrorOr<TResult>> Handle(TCommand command, CancellationToken cancellationToken)
    {
        var commandName = typeof(TCommand).Name;
        var startedAt = timeProvider.GetTimestamp();

        try
        {
            var result = await inner.Handle(command, cancellationToken);
            var elapsed = timeProvider.GetElapsedTime(startedAt).TotalMilliseconds;

            if (result.IsError)
            {
                var errorCodes = string.Join(", ", result.Errors.Select(error => error.Code));
                logger.LogWarning(
                    "{CommandName} failed in {ElapsedMilliseconds:0.0} ms with errors {ErrorCodes}",
                    commandName,
                    elapsed,
                    errorCodes);
            }
            else
            {
                logger.LogInformation("{CommandName} handled in {ElapsedMilliseconds:0.0} ms", commandName, elapsed);
            }

            return result;
        }
        catch (Exception exception) when (LogException(exception))
        {
            // Never reached: the filter logs and returns false, so the exception propagates with its original stack
            // and the global exception handler turns it into a 500 response.
            throw;
        }

        bool LogException(Exception exception)
        {
            // A request cancelled by the client is not an error.
            if (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
            {
                var elapsed = timeProvider.GetElapsedTime(startedAt).TotalMilliseconds;
                logger.LogError(
                    exception,
                    "{CommandName} threw an exception after {ElapsedMilliseconds:0.0} ms",
                    commandName,
                    elapsed);
            }

            return false;
        }
    }
}
