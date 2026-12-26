namespace VyatStat.Api.Cli;

/// <summary>
/// The commands of the host, <c>dotnet Api.dll &lt;command&gt;</c>. The host is built as usual but the web server does
/// not start; the database must already be migrated by a running API.
/// </summary>
static class CliCommands
{
    public static bool IsInvoked(string[] args) => args is [InviteCodeCli.Name or ResetPasswordCli.Name or SeedCli.Name, ..];

    // Standard output carries only the result, so a script can read it; logs go to standard error.
    public static void ConfigureLogging(ILoggingBuilder logging)
    {
        logging.AddConsole(options => options.LogToStandardErrorThreshold = LogLevel.Trace);
        logging.AddFilter("Microsoft.EntityFrameworkCore", LogLevel.Warning);
    }

    public static void ConfigureServices(IServiceCollection services, string[] args)
    {
        if (args is [SeedCli.Name, ..])
        {
            SeedCli.ConfigureServices(services);
        }
    }

    public static Task<int> Run(IServiceProvider services, string[] args, TextWriter output) => args[0] switch
    {
        InviteCodeCli.Name => InviteCodeCli.Run(services, args, output),
        ResetPasswordCli.Name => ResetPasswordCli.Run(services, args, output),
        SeedCli.Name => SeedCli.Run(services, args, output),
        _ => throw new ArgumentException($"Unknown command '{args[0]}'.", nameof(args)),
    };
}
