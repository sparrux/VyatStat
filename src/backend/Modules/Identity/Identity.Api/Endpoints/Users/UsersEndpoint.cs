using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using VyatStat.Identity.Api.Endpoints.Users.Requests;
using VyatStat.Identity.Application.Features.Users.Commands.ChangePassword;
using VyatStat.Identity.Application.Features.Users.Commands.UpdateCurrentUser;
using VyatStat.Identity.Application.Features.Users.Queries.GetCurrentUser;
using VyatStat.Identity.Application.Features.Users.Queries.GetUsers;
using VyatStat.Kernel.Api.Responses;
using VyatStat.Kernel.Application.Pagination;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Identity.Api.Endpoints.Users;

static class UsersEndpoint
{
    public static void Map(RouteGroupBuilder users)
    {
        users.MapGet("/", GetUsers)
            .AddEndpointFilter<NicknameFilter>()
            .WithName("GetUsers")
            .WithSummary("Finds users by a part of the nickname");

        users.MapGet("/me", GetCurrentUser)
            .WithName("GetCurrentUser")
            .WithSummary("Returns the signed-in user");

        users.MapPut("/me", UpdateCurrentUser)
            .WithName("UpdateCurrentUser")
            .WithSummary("Gives or changes the nickname of the signed-in user");

        users.MapPost("/me/change-password", ChangePassword)
            .WithName("ChangePassword")
            .WithSummary("Changes the password and ends the other sessions of the user");
    }

    static async Task<Results<Ok<PagedResult<UserSummary>>, ProblemHttpResult>> GetUsers(
        ICommandHandler<GetUsersQuery, PagedResult<UserSummary>> handler,
        CancellationToken cancellationToken,
        string? search = null,
        int page = Paging.DefaultPage,
        int pageSize = Paging.DefaultPageSize)
    {
        var result = await handler.Handle(new GetUsersQuery(search, page, pageSize), cancellationToken);
        return result.ToOk();
    }

    static async Task<Results<Ok<UserDetails>, ProblemHttpResult>> GetCurrentUser(
        ICommandHandler<GetCurrentUserQuery, UserDetails> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.Handle(new GetCurrentUserQuery(), cancellationToken);
        return result.ToOk();
    }

    static async Task<Results<NoContent, ProblemHttpResult>> UpdateCurrentUser(
        UpdateCurrentUserRequest request,
        ICommandHandler<UpdateCurrentUserCommand> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.Handle(new UpdateCurrentUserCommand(request.Nickname), cancellationToken);
        return result.ToNoContent();
    }

    static async Task<Results<NoContent, ProblemHttpResult>> ChangePassword(
        ChangePasswordRequest request,
        ICommandHandler<ChangePasswordCommand> handler,
        CancellationToken cancellationToken)
    {
        var command = new ChangePasswordCommand(request.CurrentPassword, request.NewPassword);
        var result = await handler.Handle(command, cancellationToken);
        return result.ToNoContent();
    }
}
