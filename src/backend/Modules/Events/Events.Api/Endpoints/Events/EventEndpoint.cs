using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using VyatStat.Events.Api.Endpoints.Events.Requests;
using VyatStat.Events.Application.Features.Events.Commands.CreateEvent;
using VyatStat.Events.Application.Features.Events.Commands.DeleteEvent;
using VyatStat.Events.Application.Features.Events.Commands.UpdateEvent;
using VyatStat.Events.Application.Features.Events.Queries.GetEvent;
using VyatStat.Kernel.Api.Responses;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Events.Api.Endpoints.Events;

static class EventEndpoint
{
    public static void Map(RouteGroupBuilder events)
    {
        events.MapPost("/", CreateEvent)
            .WithName("CreateEvent")
            .WithSummary("Creates a draft event");

        events.MapGet("/{eventId:guid}", GetEvent)
            .WithName("GetEvent")
            .WithSummary("Returns an event and what the signed-in user may do with it");

        events.MapPut("/{eventId:guid}", UpdateEvent)
            .WithName("UpdateEvent")
            .WithSummary("Replaces the information about an event");

        events.MapDelete("/{eventId:guid}", DeleteEvent)
            .WithName("DeleteEvent")
            .WithSummary("Deletes an event");
    }

    static async Task<Results<Created<CreatedResponse>, ProblemHttpResult>> CreateEvent(
        EventRequest request,
        ICommandHandler<CreateEventCommand, Guid> handler,
        CancellationToken cancellationToken)
    {
        var command = new CreateEventCommand(
            request.Name,
            request.Description ?? string.Empty,
            request.Schedule?.ToLocalSchedule()!,
            request.Privacy,
            request.RegistrationPolicy);

        var result = await handler.Handle(command, cancellationToken);
        return result.ToCreated(id => $"/api/events/{id}");
    }

    static async Task<Results<Ok<EventDetails>, ProblemHttpResult>> GetEvent(
        Guid eventId,
        ICommandHandler<GetEventQuery, EventDetails> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.Handle(new GetEventQuery(eventId), cancellationToken);
        return result.ToOk();
    }

    static async Task<Results<NoContent, ProblemHttpResult>> UpdateEvent(
        Guid eventId,
        EventRequest request,
        ICommandHandler<UpdateEventCommand> handler,
        CancellationToken cancellationToken)
    {
        var command = new UpdateEventCommand(
            eventId,
            request.Name,
            request.Description ?? string.Empty,
            request.Schedule?.ToLocalSchedule()!,
            request.Privacy,
            request.RegistrationPolicy);

        var result = await handler.Handle(command, cancellationToken);
        return result.ToNoContent();
    }

    static async Task<Results<NoContent, ProblemHttpResult>> DeleteEvent(
        Guid eventId,
        ICommandHandler<DeleteEventCommand> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.Handle(new DeleteEventCommand(eventId), cancellationToken);
        return result.ToNoContent();
    }
}
