using ErrorOr;
using Microsoft.EntityFrameworkCore;
using VyatStat.Events.Domain.Events;
using VyatStat.Kernel.Application;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Events.Application.Features.Events.Commands.PublishEvent;

sealed class PublishEventCommandHandler(ICurrentUser currentUser, IEventsDbContext context, TimeProvider timeProvider)
    : ICommandHandler<PublishEventCommand>
{
    public async Task<ErrorOr<Success>> Handle(PublishEventCommand command, CancellationToken cancellationToken)
    {
        var item = await context.Events
            .WithMembers()
            .SingleOrDefaultAsync(found => found.Id == command.EventId, cancellationToken);
        if (item is null)
        {
            return EventErrors.NotFound;
        }

        var result = item.Publish(currentUser.Id, timeProvider.GetUtcNow());
        return result.IsError ? result.Errors : await context.Save(cancellationToken);
    }
}
