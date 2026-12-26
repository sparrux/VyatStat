using ErrorOr;
using VyatStat.Identity.Application.Features.Invites.Commands.GenerateInviteCode;
using VyatStat.Identity.Application.Features.Invites.Queries.GetInviteCode;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Api.Cli;

/// <summary>
/// <c>dotnet Api.dll invite-code generate</c> and <c>dotnet Api.dll invite-code show</c>: the registration invite code
/// is managed only on the server (USE_CASES). Both print a ready link to the registration page. The host is built as
/// usual but the web server does not start; the database must already be migrated by a running API.
/// </summary>
static class InviteCodeCli
{
    /// <summary>The address of the site, for example <c>https://example.org</c>.</summary>
    public const string SiteUrlKey = "Site:Url";

    const string Name = "invite-code";

    public static bool IsInvoked(string[] args) => args.Length > 0 && args[0] == Name;

    // Standard output carries only the link, so a script can read it; logs go to standard error.
    public static void ConfigureLogging(ILoggingBuilder logging)
    {
        logging.AddConsole(options => options.LogToStandardErrorThreshold = LogLevel.Trace);
        logging.AddFilter("Microsoft.EntityFrameworkCore", LogLevel.Warning);
    }

    public static async Task<int> Run(IServiceProvider services, string[] args, TextWriter output)
    {
        // Checked first: a new code makes the old one useless, so it must not be generated and then lost
        var siteUrl = services.GetRequiredService<IConfiguration>()[SiteUrlKey];
        if (!Uri.TryCreate(siteUrl, UriKind.Absolute, out var site))
        {
            await Console.Error.WriteLineAsync(
                $"Set the address of the site in '{SiteUrlKey}', for example https://example.org.");
            return 1;
        }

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

        // The page reads the code from the fragment: a browser does not send it, so it stays out of the server logs
        await output.WriteLineAsync(new Uri(site, $"/register#code={code.Value}").AbsoluteUri);
        return 0;
    }
}
