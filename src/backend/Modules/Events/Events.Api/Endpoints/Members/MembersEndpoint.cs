using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using VyatStat.Events.Api.Endpoints.Members.Requests;
using VyatStat.Events.Application.Features.Members.Commands.AddMember;
using VyatStat.Events.Application.Features.Members.Commands.AssignRoles;
using VyatStat.Events.Application.Features.Members.Commands.LeaveEvent;
using VyatStat.Events.Application.Features.Members.Commands.RemoveMember;
using VyatStat.Events.Application.Features.Members.Queries.GetCandidates;
using VyatStat.Events.Application.Features.Members.Queries.GetMembers;
using VyatStat.Kernel.Api.Responses;
using VyatStat.Kernel.Application.Pagination;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Events.Api.Endpoints.Members;

static class MembersEndpoint
{
    public static void Map(RouteGroupBuilder events)
    {
        var members = events.MapGroup("/{eventId:guid}/members");

        members.MapGet("/", GetMembers)
            .WithName("GetMembers")
            .WithSummary("Lists the members of an event by the role, then by the date of joining");

        members.MapPost("/", AddMember)
            .WithName("AddMember")
            .WithSummary("Adds a user as a participant without an application");

        members.MapDelete("/{memberId:guid}", RemoveMember)
            .WithName("RemoveMember")
            .WithSummary("Removes a member from an event");

        members.MapPut("/{memberId:guid}/roles", AssignRoles)
            .WithName("AssignRoles")
            .WithSummary("Replaces the roles of a member");

        events.MapGet("/{eventId:guid}/candidates", GetCandidates)
            .WithName("GetCandidates")
            .WithSummary("Finds users to add to an event by a part of the nickname");

        events.MapPost("/{eventId:guid}/leave", LeaveEvent)
            .WithName("LeaveEvent")
            .WithSummary("Ends the membership of the signed-in user");
    }

    static async Task<Results<Ok<PagedResult<MemberSummary>>, ProblemHttpResult>> GetMembers(
        Guid eventId,
        ICommandHandler<GetMembersQuery, PagedResult<MemberSummary>> handler,
        CancellationToken cancellationToken,
        int page = Paging.DefaultPage,
        int pageSize = Paging.DefaultPageSize)
    {
        var result = await handler.Handle(new GetMembersQuery(eventId, page, pageSize), cancellationToken);
        return result.ToOk();
    }

    static async Task<Results<Created<CreatedResponse>, ProblemHttpResult>> AddMember(
        Guid eventId,
        AddMemberRequest request,
        ICommandHandler<AddMemberCommand, Guid> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.Handle(new AddMemberCommand(eventId, request.UserId), cancellationToken);
        return result.ToCreated(id => $"/api/events/{eventId}/members/{id}");
    }

    static async Task<Results<NoContent, ProblemHttpResult>> RemoveMember(
        Guid eventId,
        Guid memberId,
        ICommandHandler<RemoveMemberCommand> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.Handle(new RemoveMemberCommand(eventId, memberId), cancellationToken);
        return result.ToNoContent();
    }

    static async Task<Results<NoContent, ProblemHttpResult>> AssignRoles(
        Guid eventId,
        Guid memberId,
        AssignRolesRequest request,
        ICommandHandler<AssignRolesCommand> handler,
        CancellationToken cancellationToken)
    {
        var command = new AssignRolesCommand(eventId, memberId, request.RoleIds);

        var result = await handler.Handle(command, cancellationToken);
        return result.ToNoContent();
    }

    static async Task<Results<Ok<PagedResult<CandidateSummary>>, ProblemHttpResult>> GetCandidates(
        Guid eventId,
        ICommandHandler<GetCandidatesQuery, PagedResult<CandidateSummary>> handler,
        CancellationToken cancellationToken,
        string? search = null,
        int page = Paging.DefaultPage,
        int pageSize = Paging.DefaultPageSize)
    {
        var result = await handler.Handle(
            new GetCandidatesQuery(eventId, search, page, pageSize), cancellationToken);
        return result.ToOk();
    }

    static async Task<Results<NoContent, ProblemHttpResult>> LeaveEvent(
        Guid eventId,
        ICommandHandler<LeaveEventCommand> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.Handle(new LeaveEventCommand(eventId), cancellationToken);
        return result.ToNoContent();
    }
}
