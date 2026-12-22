using ErrorOr;
using Microsoft.EntityFrameworkCore;
using VyatStat.Events.Domain.Events;
using VyatStat.Kernel.Application;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Events.Application.Features.Events.Commands.UpdateEvent;

sealed class UpdateEventCommandHandler(ICurrentUser currentUser, IEventsDbContext context, TimeProvider timeProvider)
    : ICommandHandler<UpdateEventCommand>
{
    public async Task<ErrorOr<Success>> Handle(UpdateEventCommand command, CancellationToken cancellationToken)
    {
        var schedule = command.Schedule.ToSchedule();
        if (schedule.IsError)
        {
            return schedule.Errors;
        }

        var item = await context.Events
            .WithMembers()
            .SingleOrDefaultAsync(found => found.Id == command.EventId, cancellationToken);
        if (item is null)
        {
            return EventErrors.NotFound;
        }

        var result = item.Edit(
            currentUser.Id,
            command.Name,
            command.Description,
            schedule.Value,
            command.Privacy,
            command.RegistrationPolicy,
            timeProvider.GetUtcNow());
        return result.IsError ? result.Errors : await context.Save(cancellationToken);
    }
}
