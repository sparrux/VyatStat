using ErrorOr;
using Microsoft.EntityFrameworkCore;
using VyatStat.Events.Application.Features.Events;
using VyatStat.Events.Domain.Events;
using VyatStat.Kernel.Application;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Events.Application.Features.Registrations.Commands.ApproveRegistration;

sealed class ApproveRegistrationCommandHandler(
    ICurrentUser currentUser,
    IEventsDbContext context,
    TimeProvider timeProvider) : ICommandHandler<ApproveRegistrationCommand>
{
    public async Task<ErrorOr<Success>> Handle(ApproveRegistrationCommand command, CancellationToken cancellationToken)
    {
        var item = await context.Events
            .WithParts()
            .FirstOrDefaultAsync(found => found.Id == command.EventId, cancellationToken);
        if (item is null)
        {
            return EventErrors.NotFound;
        }

        var result = item.ApproveRegistration(command.RegistrationId, currentUser.Id, timeProvider.GetUtcNow());
        return result.IsError ? result.Errors : await context.Save(cancellationToken);
    }
}
