using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using VyatStat.Identity.Application.Users.RegisterUser;
using VyatStat.Kernel.Api.Responses;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Identity.Api.Users.RegisterUser;

// POST /api/auth/register: registration by the invite link (USE_CASES). The session comes with sign-in (#16).
static class RegisterUserEndpoint
{
    public static void Map(RouteGroupBuilder auth) =>
        auth.MapPost("/register", Handle)
            .WithName("RegisterUser")
            .WithSummary("Registers a user by the invite code");

    static async Task<Results<NoContent, ProblemHttpResult>> Handle(
        RegisterUserRequest request,
        ICommandHandler<RegisterUserCommand, Guid> handler,
        CancellationToken cancellationToken)
    {
        var command = new RegisterUserCommand(
            request.InviteCode,
            request.Login,
            request.Password,
            request.Nickname,
            request.Email);

        var result = await handler.Handle(command, cancellationToken);
        return result.ToNoContent();
    }
}

/// <summary>The registration form.</summary>
/// <param name="InviteCode">The code from the invite link.</param>
/// <param name="Login">6–64 Latin letters, digits, <c>_ . -</c>; unique ignoring case.</param>
/// <param name="Password">6–64 characters with an uppercase letter, a digit and a special character.</param>
/// <param name="Nickname">2–24 Russian or Latin letters, digits, spaces, <c>_ . -</c>.</param>
/// <param name="Email">Optional email.</param>
public sealed record RegisterUserRequest(
    string InviteCode,
    string Login,
    string Password,
    string Nickname,
    string? Email);
