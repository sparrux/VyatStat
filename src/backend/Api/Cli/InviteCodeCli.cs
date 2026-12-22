using ErrorOr;
using VyatStat.Identity.Application.Features.Invites.Commands.GenerateInviteCode;
using VyatStat.Identity.Application.Features.Invites.Queries.GetInviteCode;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Api.Cli;

/// <summary>
/// <c>dotnet Api.dll invite-code generate</c> and <c>dotnet Api.dll invite-code show</c>: the registration invite code
/// is managed only on the server (USE_CASES). The host is built as usual but the web server does not start; the database must already be
/// migrated by a running API.
/// </summary>
static class InviteCodeCli
{
    const string Name = "invite-code";

    public static bool IsInvoked(string[] args) => args.Length > 0 && args[0] == Name;

    // Standard output carries only the code, so a script can read it; logs go to standard error.
    public static void ConfigureLogging(ILoggingBuilder logging)
    {
        logging.AddConsole(options => options.LogToStandardErrorThreshold = LogLevel.Trace);
        logging.AddFilter("Microsoft.EntityFrameworkCore", LogLevel.Warning);
    }

    public static async Task<int> Run(IServiceProvider services, string[] args)
    {
        await using var scope = services.CreateAsyncScope();
        var provider = scope.ServiceProvider;

        var result = args switch
        {
            [_, "generate"] => await provider
                .GetRequiredService<ICommandHandler<GenerateInviteCodeCommand, string>>()
                .Handle(new GenerateInviteCodeCommand(), CancellationToken.None),
            [_, "show"] => await provider
                .GetRequiredService<ICommandHandler<GetInviteCodeQuery, string>>()
                .Handle(new GetInviteCodeQuery(), CancellationToken.None),
            _ => (ErrorOr<string>?)null,
        };

        if (result is not { } code)
        {
            await Console.Error.WriteLineAsync($"Usage: {Name} generate | {Name} show");
            return 2;
        }

        if (code.IsError)
        {
            await Console.Error.WriteLineAsync(code.FirstError.Type == ErrorType.NotFound
                ? $"No invite code yet: run '{Name} generate'."
                : code.FirstError.Description);
            return 1;
        }

        await Console.Out.WriteLineAsync(code.Value);
        return 0;
    }
}
