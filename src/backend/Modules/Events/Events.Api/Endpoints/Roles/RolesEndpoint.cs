using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using VyatStat.Events.Api.Endpoints.Roles.Requests;
using VyatStat.Events.Application.Features.Roles.Commands.CreateRole;
using VyatStat.Events.Application.Features.Roles.Commands.DeleteRole;
using VyatStat.Events.Application.Features.Roles.Commands.UpdateRole;
using VyatStat.Events.Application.Features.Roles.Queries.GetRoles;
using VyatStat.Kernel.Api.Responses;
using VyatStat.Kernel.Application.Pagination;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Events.Api.Endpoints.Roles;

static class RolesEndpoint
{
    public static void Map(RouteGroupBuilder events)
    {
        var roles = events.MapGroup("/{eventId:guid}/roles");

        roles.MapGet("/", GetRoles)
            .WithName("GetRoles")
            .WithSummary("Lists the roles of an event with their rights, the built-in ones first");

        roles.MapPost("/", CreateRole)
            .WithName("CreateRole")
            .WithSummary("Creates a custom role");

        roles.MapPut("/{roleId:guid}", UpdateRole)
            .WithName("UpdateRole")
            .WithSummary("Replaces the name and the rights of a role");

        roles.MapDelete("/{roleId:guid}", DeleteRole)
            .WithName("DeleteRole")
            .WithSummary("Deletes a custom role");
    }

    static async Task<Results<Ok<PagedResult<RoleSummary>>, ProblemHttpResult>> GetRoles(
        Guid eventId,
        ICommandHandler<GetRolesQuery, PagedResult<RoleSummary>> handler,
        CancellationToken cancellationToken,
        int page = Paging.DefaultPage,
        int pageSize = Paging.DefaultPageSize)
    {
        var result = await handler.Handle(new GetRolesQuery(eventId, page, pageSize), cancellationToken);
        return result.ToOk();
    }

    static async Task<Results<Created<CreatedResponse>, ProblemHttpResult>> CreateRole(
        Guid eventId,
        RoleRequest request,
        ICommandHandler<CreateRoleCommand, Guid> handler,
        CancellationToken cancellationToken)
    {
        var command = new CreateRoleCommand(eventId, request.Name, request.Permissions?.ToPermissions()!);

        var result = await handler.Handle(command, cancellationToken);
        return result.ToCreated(id => $"/api/events/{eventId}/roles/{id}");
    }

    static async Task<Results<NoContent, ProblemHttpResult>> UpdateRole(
        Guid eventId,
        Guid roleId,
        RoleRequest request,
        ICommandHandler<UpdateRoleCommand> handler,
        CancellationToken cancellationToken)
    {
        var command = new UpdateRoleCommand(eventId, roleId, request.Name, request.Permissions?.ToPermissions()!);

        var result = await handler.Handle(command, cancellationToken);
        return result.ToNoContent();
    }

    static async Task<Results<NoContent, ProblemHttpResult>> DeleteRole(
        Guid eventId,
        Guid roleId,
        ICommandHandler<DeleteRoleCommand> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.Handle(new DeleteRoleCommand(eventId, roleId), cancellationToken);
        return result.ToNoContent();
    }
}
