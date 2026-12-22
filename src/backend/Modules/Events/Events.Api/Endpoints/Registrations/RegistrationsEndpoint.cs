using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using VyatStat.Events.Application.Features.Registrations.Commands.ApproveRegistration;
using VyatStat.Events.Application.Features.Registrations.Commands.CancelRegistration;
using VyatStat.Events.Application.Features.Registrations.Commands.RejectRegistration;
using VyatStat.Events.Application.Features.Registrations.Commands.SubmitRegistration;
using VyatStat.Events.Application.Features.Registrations.Queries.GetRegistrations;
using VyatStat.Events.Domain.Events;
using VyatStat.Kernel.Api.Requests;
using VyatStat.Kernel.Api.Responses;
using VyatStat.Kernel.Application.Pagination;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Events.Api.Endpoints.Registrations;

static class RegistrationsEndpoint
{
    public static void Map(RouteGroupBuilder events)
    {
        var registrations = events.MapGroup("/{eventId:guid}/registrations");

        registrations.MapGet("/", GetRegistrations)
            .WithName("GetRegistrations")
            .WithSummary("Lists the applications for an event, the oldest first");

        registrations.MapPost("/", SubmitRegistration)
            .WithName("SubmitRegistration")
            .WithSummary("Submits an application of the signed-in user");

        registrations.MapPost("/{registrationId:guid}/cancel", CancelRegistration)
            .WithName("CancelRegistration")
            .WithSummary("Withdraws a pending application of the signed-in user");

        registrations.MapPost("/{registrationId:guid}/approve", ApproveRegistration)
            .WithName("ApproveRegistration")
            .WithSummary("Approves a pending application and makes the applicant a participant");

        registrations.MapPost("/{registrationId:guid}/reject", RejectRegistration)
            .WithName("RejectRegistration")
            .WithSummary("Rejects a pending application");
    }

    static async Task<Results<Ok<PagedResult<RegistrationSummary>>, ProblemHttpResult>> GetRegistrations(
        Guid eventId,
        ICommandHandler<GetRegistrationsQuery, PagedResult<RegistrationSummary>> handler,
        CancellationToken cancellationToken,
        EnumParameter<RegistrationStatus>? status = null,
        int page = Paging.DefaultPage,
        int pageSize = Paging.DefaultPageSize)
    {
        var result = await handler.Handle(
            new GetRegistrationsQuery(eventId, status?.Value, page, pageSize), cancellationToken);
        return result.ToOk();
    }

    static async Task<Results<Created<CreatedResponse>, ProblemHttpResult>> SubmitRegistration(
        Guid eventId,
        ICommandHandler<SubmitRegistrationCommand, Guid> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.Handle(new SubmitRegistrationCommand(eventId), cancellationToken);
        return result.ToCreated(id => $"/api/events/{eventId}/registrations/{id}");
    }

    static async Task<Results<NoContent, ProblemHttpResult>> CancelRegistration(
        Guid eventId,
        Guid registrationId,
        ICommandHandler<CancelRegistrationCommand> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.Handle(new CancelRegistrationCommand(eventId, registrationId), cancellationToken);
        return result.ToNoContent();
    }

    static async Task<Results<NoContent, ProblemHttpResult>> ApproveRegistration(
        Guid eventId,
        Guid registrationId,
        ICommandHandler<ApproveRegistrationCommand> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.Handle(new ApproveRegistrationCommand(eventId, registrationId), cancellationToken);
        return result.ToNoContent();
    }

    static async Task<Results<NoContent, ProblemHttpResult>> RejectRegistration(
        Guid eventId,
        Guid registrationId,
        ICommandHandler<RejectRegistrationCommand> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.Handle(new RejectRegistrationCommand(eventId, registrationId), cancellationToken);
        return result.ToNoContent();
    }
}
