using ErrorOr;
using VyatStat.Events.Application.Features.Events.Abstractions;
using VyatStat.Events.Domain.Events;
using VyatStat.Kernel.Application;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Events.Application.Features.Events.Commands.UpdateEvent;

sealed class UpdateEventCommandHandler(ICurrentUser currentUser, IEventRepository events, TimeProvider timeProvider)
    : ICommandHandler<UpdateEventCommand>
{
    public async Task<ErrorOr<Success>> Handle(UpdateEventCommand command, CancellationToken cancellationToken)
    {
        var schedule = command.Schedule.ToSchedule();
        if (schedule.IsError)
        {
            return schedule.Errors;
        }

        var item = await events.Find(command.EventId, cancellationToken);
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
        return result.IsError ? result.Errors : await events.Save(cancellationToken);
    }
}
