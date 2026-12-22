using ErrorOr;
using Microsoft.EntityFrameworkCore;
using VyatStat.Events.Application.Features.Events;
using VyatStat.Events.Domain.Events;
using VyatStat.Identity.Contracts;
using VyatStat.Kernel.Application;
using VyatStat.Kernel.Application.Pagination;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Events.Application.Features.Registrations.Queries.GetRegistrations;

sealed class GetRegistrationsQueryHandler(
    ICurrentUser currentUser,
    IEventsDbContext context,
    IUserDirectory users
) : ICommandHandler<GetRegistrationsQuery, PagedResult<RegistrationSummary>>
{
    public async Task<ErrorOr<PagedResult<RegistrationSummary>>> Handle(
        GetRegistrationsQuery query,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.Id;

        var access = await context.Events
            .VisibleTo(userId)
            .Where(item => item.Id == query.EventId)
            .Select(item => new
            {
                CanManage = item.Actors
                    .Where(actor => actor.UserId == userId)
                    .SelectMany(actor => actor.Roles)
                    .Any(assigned => assigned.Role.Permissions.CanManageRegistrations),
            })
            .FirstOrDefaultAsync(cancellationToken);
        if (access is null)
        {
            return EventErrors.NotFound;
        }

        if (!access.CanManage)
        {
            return EventErrors.Forbidden;
        }

        var page = await context.Events
            .AsNoTracking()
            .Where(item => item.Id == query.EventId)
            .SelectMany(item => item.Registrations)
            .Where(registration => query.Status == null || registration.Status == query.Status)
            .OrderBy(registration => registration.CreatedAt)
            .ThenBy(registration => registration.Id)
            .ToPagedResultAsync(query, cancellationToken);

        var nicknames = await users.GetNicknames(
            [.. page.Items.Select(registration => registration.UserId).Distinct()],
            cancellationToken);

        return new PagedResult<RegistrationSummary>(
            [.. page.Items.Select(registration => new RegistrationSummary(
                registration.Id,
                registration.UserId,
                // Users are never deleted, so every applicant has a nickname.
                nicknames[registration.UserId],
                registration.Status,
                registration.CreatedAt,
                registration.ResolvedAt,
                registration.RejectionReason))],
            page.Page,
            page.PageSize,
            page.TotalCount);
    }
}
