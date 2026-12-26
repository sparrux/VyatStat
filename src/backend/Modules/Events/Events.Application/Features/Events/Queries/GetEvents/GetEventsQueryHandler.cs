using System.Linq.Expressions;
using ErrorOr;
using Microsoft.EntityFrameworkCore;
using VyatStat.Events.Application.Features.Events.Queries.GetEvent;
using VyatStat.Events.Domain.Events;
using VyatStat.Kernel.Application;
using VyatStat.Kernel.Application.Pagination;
using VyatStat.Kernel.Application.Persistence;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Events.Application.Features.Events.Queries.GetEvents;

sealed class GetEventsQueryHandler(ICurrentUser currentUser, IEventsDbContext context)
    : ICommandHandler<GetEventsQuery, PagedResult<EventSummary>>
{
    public async Task<ErrorOr<PagedResult<EventSummary>>> Handle(
        GetEventsQuery query,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.Id;
        var events = InvolvedIn(context.Events.AsNoTracking().VisibleTo(userId), query.Involvement, userId);

        if (!string.IsNullOrEmpty(query.Search))
        {
            var pattern = LikePattern.Contains(query.Search);
            events = events.Where(item => EF.Functions.ILike(item.Name, pattern, LikePattern.Escape));
        }

        // Npgsql accepts only UTC, and a client may send another offset.
        if (query.From?.ToUniversalTime() is { } from)
        {
            events = events.Where(item => item.Schedule.EndsAt > from);
        }

        if (query.To?.ToUniversalTime() is { } to)
        {
            events = events.Where(item => item.Schedule.StartsAt < to);
        }

        return await Sort(events, query.SortBy, query.SortOrder)
            .Select(item => new EventSummary(
                item.Id,
                item.Name,
                new EventSchedule(item.Schedule.StartsAt, item.Schedule.EndsAt, item.Schedule.TimeZoneId),
                item.Status,
                item.Privacy,
                item.RegistrationStatus,
                item.CreatedAt,
                item.Actors.Any(actor => actor.UserId == userId),
                item.Actors.Count))
            .ToPagedResultAsync(query, cancellationToken);
    }

    static IQueryable<Event> InvolvedIn(IQueryable<Event> events, EventInvolvement? involvement, Guid userId) =>
        involvement switch
        {
            EventInvolvement.Member => events.Where(item => item.Actors.Any(actor => actor.UserId == userId)),
            EventInvolvement.Applied => events.Where(item => item.Registrations.Any(registration =>
                registration.UserId == userId && registration.Status == RegistrationStatus.Pending)),
            _ => events.Where(item => item.Status != EventStatus.Draft),
        };

    static IOrderedQueryable<Event> Sort(IQueryable<Event> events, EventSortBy sortBy, SortOrder order)
    {
        Expression<Func<Event, DateTimeOffset>> date = sortBy == EventSortBy.CreatedAt
            ? item => item.CreatedAt
            : item => item.Schedule.StartsAt;

        return order == SortOrder.Asc
            ? events.OrderBy(date).ThenBy(item => item.Id)
            : events.OrderByDescending(date).ThenByDescending(item => item.Id);
    }
}
