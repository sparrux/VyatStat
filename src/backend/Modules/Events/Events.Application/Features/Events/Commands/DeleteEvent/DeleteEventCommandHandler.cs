using ErrorOr;
using VyatStat.Events.Application.Features.Events.Abstractions;
using VyatStat.Events.Domain.Events;
using VyatStat.Kernel.Application;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Events.Application.Features.Events.Commands.DeleteEvent;

sealed class DeleteEventCommandHandler(ICurrentUser currentUser, IEventRepository events, TimeProvider timeProvider)
    : ICommandHandler<DeleteEventCommand>
{
    public async Task<ErrorOr<Success>> Handle(DeleteEventCommand command, CancellationToken cancellationToken)
    {
        var item = await events.Find(command.EventId, cancellationToken);
        if (item is null)
        {
            return EventErrors.NotFound;
        }

        var result = item.Delete(currentUser.Id, timeProvider.GetUtcNow());
        return result.IsError ? result.Errors : await events.Save(cancellationToken);
    }
}
