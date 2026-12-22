using ErrorOr;
using Microsoft.EntityFrameworkCore;
using VyatStat.Events.Application.Features.Events;
using VyatStat.Events.Domain.Events;
using VyatStat.Kernel.Application;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Events.Application.Features.Roles.Commands.CreateRole;

sealed class CreateRoleCommandHandler(ICurrentUser currentUser, IEventsDbContext context, TimeProvider timeProvider)
    : ICommandHandler<CreateRoleCommand, Guid>
{
    public async Task<ErrorOr<Guid>> Handle(CreateRoleCommand command, CancellationToken cancellationToken)
    {
        var item = await context.Events
            .WithParts()
            .FirstOrDefaultAsync(found => found.Id == command.EventId, cancellationToken);
        if (item is null)
        {
            return EventErrors.NotFound;
        }

        var result = item.CreateRole(command.Name, command.Permissions, currentUser.Id, timeProvider.GetUtcNow());
        if (result.IsError)
        {
            return result.Errors;
        }

        var saved = await context.Save(cancellationToken);
        return saved.IsError ? saved.Errors : result.Value.Id;
    }
}
