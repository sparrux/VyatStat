using ErrorOr;
using Microsoft.EntityFrameworkCore;
using VyatStat.Events.Application.Features.Events;
using VyatStat.Events.Domain.Events;
using VyatStat.Identity.Contracts;
using VyatStat.Kernel.Application;
using VyatStat.Kernel.Application.Pagination;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Events.Application.Features.Members.Queries.GetMembers;

sealed class GetMembersQueryHandler(
    ICurrentUser currentUser,
    IEventsDbContext context,
    IUserDirectory users
) : ICommandHandler<GetMembersQuery, PagedResult<MemberSummary>>
{
    public async Task<ErrorOr<PagedResult<MemberSummary>>> Handle(
        GetMembersQuery query,
        CancellationToken cancellationToken)
    {
        var isVisible = await context.Events
            .VisibleTo(currentUser.Id)
            .AnyAsync(item => item.Id == query.EventId, cancellationToken);
        if (!isVisible)
        {
            return EventErrors.NotFound;
        }

        var page = await context.Events
            .AsNoTracking()
            .Where(item => item.Id == query.EventId)
            .SelectMany(item => item.Actors)
            // By the highest role. The kinds are strings in the database, so their order is spelled out.
            .OrderBy(actor =>
                actor.Roles.Any(assigned => assigned.Role.Kind == EventRoleKind.Creator) ? 0
                : actor.Roles.Any(assigned => assigned.Role.Kind == EventRoleKind.Organizer) ? 1
                : actor.Roles.Any(assigned => assigned.Role.Kind == EventRoleKind.Custom) ? 2
                : 3)
            .ThenBy(actor => actor.JoinedAt)
            .ThenBy(actor => actor.Id)
            .Select(actor => new
            {
                actor.Id,
                actor.UserId,
                actor.JoinedAt,
                Roles = actor.Roles
                    .Select(assigned => new MemberRole(assigned.Role.Id, assigned.Role.Name, assigned.Role.Kind))
                    .ToList(),
            })
            .ToPagedResultAsync(query, cancellationToken);

        var nicknames = await users.GetNicknames(
            [.. page.Items.Select(actor => actor.UserId)],
            cancellationToken);

        return new PagedResult<MemberSummary>(
            [.. page.Items.Select(actor => new MemberSummary(
                actor.Id,
                actor.UserId,
                // Users are never deleted, so every member has a nickname.
                nicknames[actor.UserId],
                actor.JoinedAt,
                // Not in SQL: there the kinds are strings and would be sorted by name.
                [.. actor.Roles.OrderBy(role => role.Kind).ThenBy(role => role.Name).ThenBy(role => role.Id)]))],
            page.Page,
            page.PageSize,
            page.TotalCount);
    }
}
