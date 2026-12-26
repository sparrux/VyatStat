using System.Net;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using VyatStat.Api.Cli;
using VyatStat.Identity.Domain.Users;

namespace VyatStat.FunctionalTests.Identity;

public sealed class ResetPasswordCliTests(DevelopmentApiFactory api) : IClassFixture<DevelopmentApiFactory>
{
    [Fact]
    public async Task RegisteredUser_ResettingPasswordInOtherLetterCase_OnlyPrintedPasswordLogsIn()
    {
        // Given
        using var client = await api.CreateCsrfClient();
        var login = await api.RegisterNewUser(client);

        // When
        var (exitCode, password) = await Run(api, "reset-password", login.ToUpperInvariant());

        // Then
        exitCode.ShouldBe(0);
        using var other = await api.CreateCsrfClient();
        using var oldLogin = await other.LogIn(login);
        oldLogin.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        using var newLogin = await other.LogIn(login, password);
        newLogin.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task OpenSession_ResettingPassword_EndsSession()
    {
        // Given: the security stamp is checked on every request instead of once a minute
        await using var host = api.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.Configure<SecurityStampValidatorOptions>(options => options.ValidationInterval = TimeSpan.Zero)));
        using var client = await host.CreateCsrfClient();
        var login = await host.RegisterNewUser(client);
        (await client.StatusOfMe()).ShouldBe(HttpStatusCode.OK);

        // When
        await Run(host, "reset-password", login);

        // Then
        (await client.StatusOfMe()).ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task LockedOutUser_ResettingPassword_CanLogInAtOnce()
    {
        // Given
        using var registered = await api.CreateCsrfClient();
        var login = await api.RegisterNewUser(registered);
        using var client = await api.CreateCsrfClient();
        for (var attempt = 0; attempt < UserConstraints.MaxFailedLogins; attempt++)
        {
            using var failed = await client.LogIn(login, "Wrong1!");
        }

        using var locked = await client.LogIn(login);
        locked.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        // When
        var (_, password) = await Run(api, "reset-password", login);

        // Then
        using var response = await client.LogIn(login, password);
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task UnknownLogin_ResettingPassword_FailsWithoutOutput()
    {
        // When
        var (exitCode, output) = await Run(api, "reset-password", IdentityApi.NewLogin());

        // Then
        exitCode.ShouldBe(1);
        output.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("reset-password")]
    [InlineData("reset-password", " ")]
    [InlineData("reset-password", "tester_1", "Secret1!")]
    public async Task WrongArguments_ResettingPassword_FailsAsWrongUsage(params string[] args)
    {
        // When
        var (exitCode, output) = await Run(api, args);

        // Then
        exitCode.ShouldBe(2);
        output.ShouldBeEmpty();
    }

    static async Task<(int ExitCode, string Output)> Run(WebApplicationFactory<Program> host, params string[] args)
    {
        await using var output = new StringWriter();
        CliCommands.IsInvoked(args).ShouldBeTrue();
        var exitCode = await CliCommands.Run(host.Services, args, output);
        return (exitCode, output.ToString().Trim());
    }
}
