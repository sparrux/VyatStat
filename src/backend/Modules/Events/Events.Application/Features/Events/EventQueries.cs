using Microsoft.EntityFrameworkCore;
using VyatStat.Events.Domain.Events;

namespace VyatStat.Events.Application.Features.Events;

static class EventQueries
{
    /// <summary>The events the user may know about: <see cref="Event.IsVisibleTo"/> in SQL. Keep the two the same.</summary>
    public static IQueryable<Event> VisibleTo(this IQueryable<Event> events, Guid userId) =>
        events.Where(item =>
            item.Actors.Any(actor => actor.UserId == userId)
            || item.Registrations.Any(registration =>
                registration.UserId == userId && registration.Status == RegistrationStatus.Pending)
            || (item.Privacy == EventPrivacy.Public && item.Status != EventStatus.Draft));

    /// <summary>
    /// Loads the whole aggregate: members, roles and applications. Every command needs it, whatever it does: without
    /// the members the user looks like a stranger, and without the applications a due start (ADR-009) would leave them
    /// pending.
    /// </summary>
    // Split: one query would repeat the event with its description for every role, member and application.
    public static IQueryable<Event> WithParts(this IQueryable<Event> events) =>
        events
            .Include(item => item.Roles)
            .Include(item => item.Registrations)
            .Include(item => item.Actors)
            .ThenInclude(actor => actor.Roles)
            .ThenInclude(assigned => assigned.Role)
            .AsSplitQuery();
}
