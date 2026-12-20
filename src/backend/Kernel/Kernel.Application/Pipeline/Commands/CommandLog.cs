using Microsoft.Extensions.Logging;

namespace VyatStat.Kernel.Application.Pipeline.Commands;

// Log messages of the logging pipeline step, generated at compile time.
static partial class CommandLog
{
    [LoggerMessage(Level = LogLevel.Information, Message = "{CommandName} handled in {ElapsedMilliseconds:0.0} ms")]
    public static partial void Handled(ILogger logger, string commandName, double elapsedMilliseconds);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "{CommandName} failed in {ElapsedMilliseconds:0.0} ms with errors {ErrorCodes}")]
    public static partial void Failed(
        ILogger logger,
        string commandName,
        double elapsedMilliseconds,
        string errorCodes);

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "{CommandName} threw an exception after {ElapsedMilliseconds:0.0} ms")]
    public static partial void Threw(
        ILogger logger,
        Exception exception,
        string commandName,
        double elapsedMilliseconds);
}
