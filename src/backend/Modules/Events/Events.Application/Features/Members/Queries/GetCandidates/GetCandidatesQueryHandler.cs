using ErrorOr;
using Microsoft.EntityFrameworkCore;
using VyatStat.Events.Application.Features.Events;
using VyatStat.Events.Domain.Events;
using VyatStat.Identity.Contracts;
using VyatStat.Kernel.Application;
using VyatStat.Kernel.Application.Pagination;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Events.Application.Features.Members.Queries.GetCandidates;

sealed class GetCandidatesQueryHandler(
    ICurrentUser currentUser,
    IEventsDbContext context,
    IUserDirectory users
) : ICommandHandler<GetCandidatesQuery, PagedResult<CandidateSummary>>
{
    public async Task<ErrorOr<PagedResult<CandidateSummary>>> Handle(
        GetCandidatesQuery query,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.Id;

        var access = await context.Events
            .VisibleTo(userId)
            .Where(item => item.Id == query.EventId)
            .Select(item => new
            {
                CanAdd = item.Actors
                    .Where(actor => actor.UserId == userId)
                    .SelectMany(actor => actor.Roles)
                    .Any(assigned => assigned.Role.Permissions.CanAddActors),
            })
            .FirstOrDefaultAsync(cancellationToken);
        if (access is null)
        {
            return EventErrors.NotFound;
        }

        if (!access.CanAdd)
        {
            return EventErrors.Forbidden;
        }

        var page = await users.Find(query.Search, query, cancellationToken);

        var foundIds = page.Items.Select(user => user.Id).ToList();
        var memberIds = await context.Events
            .Where(item => item.Id == query.EventId)
            .SelectMany(item => item.Actors)
            .Where(actor => foundIds.Contains(actor.UserId))
            .Select(actor => actor.UserId)
            .ToListAsync(cancellationToken);

        return new PagedResult<CandidateSummary>(
            [.. page.Items.Select(user => new CandidateSummary(user.Id, user.Nickname, memberIds.Contains(user.Id)))],
            page.Page,
            page.PageSize,
            page.TotalCount);
    }
}
