using ErrorOr;
using Microsoft.EntityFrameworkCore;
using VyatStat.Events.Application.Features.Events;
using VyatStat.Events.Domain.Events;
using VyatStat.Kernel.Application;
using VyatStat.Kernel.Application.Pagination;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Events.Application.Features.Roles.Queries.GetRoles;

sealed class GetRolesQueryHandler(ICurrentUser currentUser, IEventsDbContext context)
    : ICommandHandler<GetRolesQuery, PagedResult<RoleSummary>>
{
    public async Task<ErrorOr<PagedResult<RoleSummary>>> Handle(
        GetRolesQuery query,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.Id;

        var access = await context.Events
            .VisibleTo(userId)
            .Where(item => item.Id == query.EventId)
            .Select(item => new { IsMember = item.Actors.Any(actor => actor.UserId == userId) })
            .FirstOrDefaultAsync(cancellationToken);
        if (access is null)
        {
            return EventErrors.NotFound;
        }

        if (!access.IsMember)
        {
            return EventErrors.Forbidden;
        }

        var page = await context.Events
            .AsNoTracking()
            .Where(item => item.Id == query.EventId)
            .SelectMany(item => item.Roles)
            // The kinds are strings in the database, so their order is spelled out.
            .OrderBy(role => role.Kind == EventRoleKind.Creator ? 0
                : role.Kind == EventRoleKind.Organizer ? 1
                : role.Kind == EventRoleKind.Participant ? 2
                : 3)
            .ThenBy(role => role.Name)
            .ThenBy(role => role.Id)
            .Select(role => new { role.Id, role.Name, role.Kind, role.Permissions })
            .ToPagedResultAsync(query, cancellationToken);

        return new PagedResult<RoleSummary>(
            [.. page.Items.Select(role =>
                new RoleSummary(role.Id, role.Name, role.Kind, RolePermissions.From(role.Permissions)))],
            page.Page,
            page.PageSize,
            page.TotalCount);
    }
}
