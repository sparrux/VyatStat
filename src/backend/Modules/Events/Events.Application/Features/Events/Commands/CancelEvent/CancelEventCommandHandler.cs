using ErrorOr;
using Microsoft.EntityFrameworkCore;
using VyatStat.Events.Domain.Events;
using VyatStat.Kernel.Application;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Events.Application.Features.Events.Commands.CancelEvent;

sealed class CancelEventCommandHandler(ICurrentUser currentUser, IEventsDbContext context, TimeProvider timeProvider)
    : ICommandHandler<CancelEventCommand>
{
    public async Task<ErrorOr<Success>> Handle(CancelEventCommand command, CancellationToken cancellationToken)
    {
        var item = await context.Events
            .WithMembers()
            .SingleOrDefaultAsync(found => found.Id == command.EventId, cancellationToken);
        if (item is null)
        {
            return EventErrors.NotFound;
        }

        var result = item.Cancel(currentUser.Id, timeProvider.GetUtcNow());
        return result.IsError ? result.Errors : await context.Save(cancellationToken);
    }
}
