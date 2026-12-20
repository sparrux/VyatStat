using Microsoft.Extensions.Logging;

namespace VyatStat.Kernel.Infrastructure.BackgroundJobs;

// Log messages of background jobs, generated at compile time.
static partial class JobLog
{
    [LoggerMessage(Level = LogLevel.Error, Message = "{JobName} run failed")]
    public static partial void Failed(ILogger logger, Exception exception, string jobName);
}
