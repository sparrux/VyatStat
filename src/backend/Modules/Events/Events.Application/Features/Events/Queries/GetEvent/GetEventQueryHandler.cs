using ErrorOr;
using VyatStat.Events.Application.Features.Events.Abstractions;
using VyatStat.Events.Domain.Events;
using VyatStat.Kernel.Application;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Events.Application.Features.Events.Queries.GetEvent;

sealed class GetEventQueryHandler(ICurrentUser currentUser, IEventReader events)
    : ICommandHandler<GetEventQuery, EventDetails>
{
    public async Task<ErrorOr<EventDetails>> Handle(GetEventQuery query, CancellationToken cancellationToken) =>
        await events.GetDetails(query.EventId, currentUser.Id, cancellationToken) is { } details
            ? details
            : EventErrors.NotFound;
}
