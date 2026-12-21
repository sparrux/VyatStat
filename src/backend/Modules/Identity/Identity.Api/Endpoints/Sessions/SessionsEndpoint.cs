using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using VyatStat.Identity.Api.Endpoints.Sessions.Requests;
using VyatStat.Identity.Application.Features.Sessions.Commands.LogInUser;
using VyatStat.Identity.Application.Features.Sessions.Commands.LogOutUser;
using VyatStat.Kernel.Api.Antiforgery;
using VyatStat.Kernel.Api.Responses;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Identity.Api.Endpoints.Sessions;

static class SessionsEndpoint
{
    public static void Map(RouteGroupBuilder auth)
    {
        auth.MapPost("/login", LogInUser)
            .AllowAnonymous()
            .WithName("LogInUser")
            .WithSummary("Starts a session by the login and the password");

        auth.MapPost("/logout", LogOutUser)
            .WithName("LogOutUser")
            .WithSummary("Ends the current session");
    }

    static async Task<Results<NoContent, ProblemHttpResult>> LogInUser(
        LogInUserRequest request,
        ICommandHandler<LogInUserCommand> handler,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var result = await handler.Handle(new LogInUserCommand(request.Login, request.Password), cancellationToken);

        if (!result.IsError)
        {
            AntiforgeryTokens.Issue(httpContext);
        }

        return result.ToNoContent();
    }

    static async Task<Results<NoContent, ProblemHttpResult>> LogOutUser(
        ICommandHandler<LogOutUserCommand> handler,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var result = await handler.Handle(new LogOutUserCommand(), cancellationToken);

        // Signing out leaves the user in the request, and the new CSRF token must be an anonymous one.
        httpContext.User = new ClaimsPrincipal(new ClaimsIdentity());
        AntiforgeryTokens.Issue(httpContext);

        return result.ToNoContent();
    }
}
