using ErrorOr;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VyatStat.Api.Cli.Seeding;

namespace VyatStat.Api.Cli;

/// <summary>
/// <c>dotnet Api.dll seed</c>: fills an empty database with made-up users and events in every status, only in
/// Development. Prints how to sign in. The dates are around the current day.
/// </summary>
static class SeedCli
{
    public const string Name = "seed";

    /// <summary>The events of the past are created by the usual commands, so the whole host needs another clock.</summary>
    public static void ConfigureServices(IServiceCollection services)
    {
        services.RemoveAll<TimeProvider>();
        services.AddSingleton<SeedClock>();
        services.AddSingleton<TimeProvider>(provider => provider.GetRequiredService<SeedClock>());
    }

    public static async Task<int> Run(IServiceProvider services, string[] args, TextWriter output)
    {
        if (!services.GetRequiredService<IHostEnvironment>().IsDevelopment())
        {
            await Console.Error.WriteLineAsync($"'{Name}' works only in Development.");
            return 1;
        }

        if (args is not [_])
        {
            await Console.Error.WriteLineAsync($"Usage: {Name}");
            return 2;
        }

        var sender = new SeedSender(services);

        var users = await SeedUsers.Create(sender);
        if (users.IsError)
        {
            await Console.Error.WriteLineAsync(users.FirstError.Type == ErrorType.Conflict
                ? "The database already has the made-up users."
                : users.FirstError.Description);
            return 1;
        }

        await new SeedEvents(sender, services.GetRequiredService<SeedClock>(), users.Value).Create();

        await output.WriteLineAsync($"Login: {SeedUsers.MainLogin} or {SeedUsers.OrganizerLogin}");
        await output.WriteLineAsync($"Password: {SeedUsers.Password}");
        await output.WriteLineAsync("A running API starts and completes the events of the past within a minute.");
        return 0;
    }
}
