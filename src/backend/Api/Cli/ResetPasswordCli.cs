using VyatStat.Identity.Application.Features.Users.Commands.ResetPassword;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Api.Cli;

/// <summary>
/// <c>dotnet Api.dll reset-password &lt;login&gt;</c>: gives a user who forgot the password a new random one and prints
/// it (USE_CASES). There is no site administrator who could do it on the site, so access to the server is the permission.
/// </summary>
static class ResetPasswordCli
{
    public const string Name = "reset-password";

    public static async Task<int> Run(IServiceProvider services, string[] args, TextWriter output)
    {
        if (args is not [_, var login] || string.IsNullOrWhiteSpace(login))
        {
            await Console.Error.WriteLineAsync($"Usage: {Name} <login>");
            return 2;
        }

        await using var scope = services.CreateAsyncScope();

        var password = await scope.ServiceProvider
            .GetRequiredService<ICommandHandler<ResetPasswordCommand, string>>()
            .Handle(new ResetPasswordCommand(login), CancellationToken.None);

        if (password.IsError)
        {
            await Console.Error.WriteLineAsync(password.FirstError.Description);
            return 1;
        }

        await output.WriteLineAsync(password.Value);
        return 0;
    }
}
