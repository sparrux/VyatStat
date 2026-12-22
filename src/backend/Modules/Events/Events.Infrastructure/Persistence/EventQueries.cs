using VyatStat.Events.Domain.Events;

namespace VyatStat.Events.Infrastructure.Persistence;

static class EventQueries
{
    /// <summary>The events the user may know about: <see cref="Event.IsVisibleTo"/> in SQL. Keep the two the same.</summary>
    public static IQueryable<Event> VisibleTo(this IQueryable<Event> events, Guid userId) =>
        events.Where(item =>
            item.Actors.Any(actor => actor.UserId == userId)
            || (item.Privacy == EventPrivacy.Public && item.Status != EventStatus.Draft));
}
