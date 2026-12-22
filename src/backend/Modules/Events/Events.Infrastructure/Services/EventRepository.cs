using ErrorOr;
using Microsoft.EntityFrameworkCore;
using VyatStat.Events.Application.Features.Events.Abstractions;
using VyatStat.Events.Domain.Events;
using VyatStat.Events.Infrastructure.Persistence;

namespace VyatStat.Events.Infrastructure.Services;

sealed class EventRepository(EventsDbContext context) : IEventRepository
{
    // Split: one query would repeat the event with its description for every pair of a role and a member.
    public Task<Event?> Find(Guid eventId, CancellationToken cancellationToken) =>
        context.Events
            .Include(item => item.Roles)
            .Include(item => item.Actors)
            .ThenInclude(actor => actor.Roles)
            .ThenInclude(assigned => assigned.Role)
            .AsSplitQuery()
            .SingleOrDefaultAsync(item => item.Id == eventId, cancellationToken);

    public void Add(Event newEvent) => context.Events.Add(newEvent);

    public async Task<ErrorOr<Success>> Save(CancellationToken cancellationToken)
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken);
            return Result.Success;
        }
        catch (DbUpdateConcurrencyException)
        {
            return EventErrors.ChangedConcurrently;
        }
    }
}
