using ErrorOr;
using Microsoft.EntityFrameworkCore;
using VyatStat.Events.Application.Features.Events;
using VyatStat.Events.Domain.Events;
using VyatStat.Kernel.Application;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Events.Application.Features.Registrations.Commands.SubmitRegistration;

sealed class SubmitRegistrationCommandHandler(
    ICurrentUser currentUser,
    IEventsDbContext context,
    TimeProvider timeProvider) : ICommandHandler<SubmitRegistrationCommand, Guid>
{
    public async Task<ErrorOr<Guid>> Handle(SubmitRegistrationCommand command, CancellationToken cancellationToken)
    {
        var item = await context.Events
            .WithParts()
            .FirstOrDefaultAsync(found => found.Id == command.EventId, cancellationToken);
        if (item is null)
        {
            return EventErrors.NotFound;
        }

        var submitted = item.SubmitRegistration(currentUser.Id, timeProvider.GetUtcNow());
        if (submitted.IsError)
        {
            return submitted.Errors;
        }

        var saved = await context.Save(cancellationToken);
        return saved.IsError ? saved.Errors : submitted.Value.Id;
    }
}
