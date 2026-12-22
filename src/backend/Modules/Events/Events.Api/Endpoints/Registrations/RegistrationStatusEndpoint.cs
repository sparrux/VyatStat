using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using VyatStat.Events.Application.Features.Registrations.Commands.CloseRegistration;
using VyatStat.Events.Application.Features.Registrations.Commands.OpenRegistration;
using VyatStat.Kernel.Api.Responses;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Events.Api.Endpoints.Registrations;

static class RegistrationStatusEndpoint
{
    public static void Map(RouteGroupBuilder events)
    {
        events.MapPost("/{eventId:guid}/registration/open", OpenRegistration)
            .WithName("OpenRegistration")
            .WithSummary("Starts accepting applications for a published event");

        events.MapPost("/{eventId:guid}/registration/close", CloseRegistration)
            .WithName("CloseRegistration")
            .WithSummary("Stops accepting new applications; the pending ones still wait for a decision");
    }

    static async Task<Results<NoContent, ProblemHttpResult>> OpenRegistration(
        Guid eventId,
        ICommandHandler<OpenRegistrationCommand> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.Handle(new OpenRegistrationCommand(eventId), cancellationToken);
        return result.ToNoContent();
    }

    static async Task<Results<NoContent, ProblemHttpResult>> CloseRegistration(
        Guid eventId,
        ICommandHandler<CloseRegistrationCommand> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.Handle(new CloseRegistrationCommand(eventId), cancellationToken);
        return result.ToNoContent();
    }
}
