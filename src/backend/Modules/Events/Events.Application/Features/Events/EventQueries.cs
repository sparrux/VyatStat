using Microsoft.EntityFrameworkCore;
using VyatStat.Events.Domain.Events;

namespace VyatStat.Events.Application.Features.Events;

static class EventQueries
{
    /// <summary>The events the user may know about: <see cref="Event.IsVisibleTo"/> in SQL. Keep the two the same.</summary>
    public static IQueryable<Event> VisibleTo(this IQueryable<Event> events, Guid userId) =>
        events.Where(item =>
            item.Actors.Any(actor => actor.UserId == userId)
            || (item.Privacy == EventPrivacy.Public && item.Status != EventStatus.Draft));

    /// <summary>
    /// Loads the members with their roles. Every method of <see cref="Event"/> that checks the rights of a user needs
    /// them: without them the user looks like a stranger and gets <see cref="EventErrors.NotFound"/> or
    /// <see cref="EventErrors.Forbidden"/>.
    /// </summary>
    /// <remarks>
    /// <see cref="Event.Roles"/> then has only the roles some member has, not all roles of the event.
    /// </remarks>
    // Split: one query would repeat the event with its description for every role of every member.
    public static IQueryable<Event> WithMembers(this IQueryable<Event> events) =>
        events
            .Include(item => item.Actors)
            .ThenInclude(actor => actor.Roles)
            .ThenInclude(assigned => assigned.Role)
            .AsSplitQuery();
}
