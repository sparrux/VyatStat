using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using VyatStat.Identity.Api.Endpoints.Users.Requests;
using VyatStat.Identity.Application.Features.Users.Commands.RegisterUser;
using VyatStat.Kernel.Api.Responses;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Identity.Api.Endpoints.Users;

static class UsersEndpoint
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
