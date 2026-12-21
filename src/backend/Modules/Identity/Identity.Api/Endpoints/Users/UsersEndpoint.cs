using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using VyatStat.Identity.Api.Endpoints.Users.Requests;
using VyatStat.Identity.Application.Features.Users.Commands.RegisterUser;
using VyatStat.Identity.Application.Features.Users.Queries.GetCurrentUser;
using VyatStat.Kernel.Api.Antiforgery;
using VyatStat.Kernel.Api.Responses;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Identity.Api.Endpoints.Users;

static class UsersEndpoint
{
    public static void Map(RouteGroupBuilder auth)
    {
        auth.MapPost("/register", RegisterUser)
            .AllowAnonymous()
            .WithName("RegisterUser")
            .WithSummary("Registers a user by the invite code and starts a session");

        auth.MapGet("/me", GetCurrentUser)
            .WithName("GetCurrentUser")
            .WithSummary("Returns the signed-in user");
    }

    static async Task<Results<NoContent, ProblemHttpResult>> RegisterUser(
        RegisterUserRequest request,
        ICommandHandler<RegisterUserCommand, Guid> handler,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var command = new RegisterUserCommand(
            request.InviteCode,
            request.Login,
            request.Password,
            request.Nickname,
            request.Email);

        var result = await handler.Handle(command, cancellationToken);

        if (!result.IsError)
        {
            AntiforgeryTokens.Issue(httpContext);
        }

        return result.ToNoContent();
    }

    static async Task<Results<Ok<UserDetails>, ProblemHttpResult>> GetCurrentUser(
        ICommandHandler<GetCurrentUserQuery, UserDetails> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.Handle(new GetCurrentUserQuery(), cancellationToken);
        return result.ToOk();
    }
}
