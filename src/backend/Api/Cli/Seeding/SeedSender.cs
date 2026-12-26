using System.Security.Claims;
using ErrorOr;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Api.Cli.Seeding;

/// <summary>
/// Sends commands on behalf of a user, each one in its own scope, as a request does. The handlers take the user from
/// the HTTP context, and there is none in a CLI command.
/// </summary>
sealed class SeedSender(IServiceProvider services)
{
    public async Task<ErrorOr<TResult>> Send<TCommand, TResult>(TCommand command, Guid? userId = null)
        where TCommand : ICommand<TResult>
    {
        await using var scope = services.CreateAsyncScope();

        var identity = userId is { } id
            ? new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, id.ToString())], SeedCli.Name)
            : new ClaimsIdentity();
        var accessor = scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>();
        accessor.HttpContext = new DefaultHttpContext
        {
            RequestServices = scope.ServiceProvider,
            User = new ClaimsPrincipal(identity),
        };

        try
        {
            return await scope.ServiceProvider
                .GetRequiredService<ICommandHandler<TCommand, TResult>>()
                .Handle(command, CancellationToken.None);
        }
        finally
        {
            accessor.HttpContext = null;
        }
    }

    /// <summary>The made-up data is always valid, so an error here is a mistake in it.</summary>
    public async Task<TResult> Get<TCommand, TResult>(TCommand command, Guid userId)
        where TCommand : ICommand<TResult>
    {
        var result = await Send<TCommand, TResult>(command, userId);
        return result.IsError
            ? throw new InvalidOperationException($"{command}: {result.FirstError.Code}")
            : result.Value;
    }

    public Task Do<TCommand>(TCommand command, Guid userId)
        where TCommand : ICommand => Get<TCommand, Success>(command, userId);

    public Task<Guid> Create<TCommand>(TCommand command, Guid userId)
        where TCommand : ICommand<Guid> => Get<TCommand, Guid>(command, userId);
}
