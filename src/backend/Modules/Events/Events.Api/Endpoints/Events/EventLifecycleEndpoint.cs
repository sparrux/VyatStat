using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using VyatStat.Events.Application.Features.Events.Commands.CancelEvent;
using VyatStat.Events.Application.Features.Events.Commands.PublishEvent;
using VyatStat.Kernel.Api.Responses;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Events.Api.Endpoints.Events;

static class EventLifecycleEndpoint
{
    public static void Map(RouteGroupBuilder events)
    {
        events.MapPost("/{eventId:guid}/publish", PublishEvent)
            .WithName("PublishEvent")
            .WithSummary("Publishes a draft that starts in the future");

        events.MapPost("/{eventId:guid}/cancel", CancelEvent)
            .WithName("CancelEvent")
            .WithSummary("Cancels a published or ongoing event");
    }

    static async Task<Results<NoContent, ProblemHttpResult>> PublishEvent(
        Guid eventId,
        ICommandHandler<PublishEventCommand> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.Handle(new PublishEventCommand(eventId), cancellationToken);
        return result.ToNoContent();
    }

    static async Task<Results<NoContent, ProblemHttpResult>> CancelEvent(
        Guid eventId,
        ICommandHandler<CancelEventCommand> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.Handle(new CancelEventCommand(eventId), cancellationToken);
        return result.ToNoContent();
    }
}
