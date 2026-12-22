using ErrorOr;
using Microsoft.EntityFrameworkCore;
using VyatStat.Events.Application.Features.Events;
using VyatStat.Events.Domain.Events;
using VyatStat.Identity.Contracts;
using VyatStat.Kernel.Application;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Events.Application.Features.Members.Commands.AddMember;

sealed class AddMemberCommandHandler(
    ICurrentUser currentUser,
    IEventsDbContext context,
    IUserDirectory users,
    TimeProvider timeProvider) : ICommandHandler<AddMemberCommand, Guid>
{
    public async Task<ErrorOr<Guid>> Handle(AddMemberCommand command, CancellationToken cancellationToken)
    {
        var item = await context.Events
            .WithParts()
            .FirstOrDefaultAsync(found => found.Id == command.EventId, cancellationToken);
        if (item is null)
        {
            return EventErrors.NotFound;
        }

        var added = item.AddActor(command.UserId, currentUser.Id, timeProvider.GetUtcNow());
        if (added.IsError)
        {
            return added.Errors;
        }

        // After the aggregate: a user without the right gets its error, whoever they try to add.
        var nicknames = await users.GetNicknames([command.UserId], cancellationToken);
        if (!nicknames.ContainsKey(command.UserId))
        {
            return MemberErrors.UserNotFound;
        }

        var saved = await context.Save(cancellationToken);
        return saved.IsError ? saved.Errors : added.Value.Id;
    }
}
