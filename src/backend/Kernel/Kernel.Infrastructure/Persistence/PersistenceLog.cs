using Microsoft.Extensions.Logging;

namespace VyatStat.Kernel.Infrastructure.Persistence;

// Log messages of the persistence infrastructure, generated at compile time.
static partial class PersistenceLog
{
    [LoggerMessage(Level = LogLevel.Information, Message = "{ContextName} database is up to date")]
    public static partial void UpToDate(ILogger logger, string contextName);

    [LoggerMessage(Level = LogLevel.Information, Message = "{ContextName} database migrated: {Migrations}")]
    public static partial void Migrated(ILogger logger, string contextName, IEnumerable<string> migrations);
}
