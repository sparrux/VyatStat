using ErrorOr;
using VyatStat.Events.Application.Features.Events.Abstractions;
using VyatStat.Events.Domain.Events;
using VyatStat.Kernel.Application;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Events.Application.Features.Events.Commands.CancelEvent;

sealed class CancelEventCommandHandler(ICurrentUser currentUser, IEventRepository events, TimeProvider timeProvider)
    : ICommandHandler<CancelEventCommand>
{
    public async Task<ErrorOr<Success>> Handle(CancelEventCommand command, CancellationToken cancellationToken)
    {
        var item = await events.Find(command.EventId, cancellationToken);
        if (item is null)
        {
            return EventErrors.NotFound;
        }

        var result = item.Cancel(currentUser.Id, timeProvider.GetUtcNow());
        return result.IsError ? result.Errors : await events.Save(cancellationToken);
    }
}
