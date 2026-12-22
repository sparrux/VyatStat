using ErrorOr;
using VyatStat.Events.Domain.Events;
using VyatStat.Kernel.Application;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Events.Application.Features.Events.Commands.CreateEvent;

sealed class CreateEventCommandHandler(ICurrentUser currentUser, IEventsDbContext context, TimeProvider timeProvider)
    : ICommandHandler<CreateEventCommand, Guid>
{
    public async Task<ErrorOr<Guid>> Handle(CreateEventCommand command, CancellationToken cancellationToken)
    {
        var schedule = command.Schedule.ToSchedule();
        if (schedule.IsError)
        {
            return schedule.Errors;
        }

        var created = Event.Create(
            currentUser.Id,
            command.Name,
            command.Description,
            schedule.Value,
            command.Privacy,
            command.RegistrationPolicy,
            timeProvider.GetUtcNow());

        context.Events.Add(created);

        var saved = await context.Save(cancellationToken);
        return saved.IsError ? saved.Errors : created.Id;
    }
}
