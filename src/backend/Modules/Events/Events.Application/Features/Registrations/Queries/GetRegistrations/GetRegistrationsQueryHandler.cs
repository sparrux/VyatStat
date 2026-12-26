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

        var registrations = context.Events
            .AsNoTracking()
            .Where(item => item.Id == query.EventId)
            .SelectMany(item => item.Registrations);
        var page = await Select(registrations, query.IsResolved).ToPagedResultAsync(query, cancellationToken);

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

    static IOrderedQueryable<Registration> Select(IQueryable<Registration> registrations, bool? isResolved)
    {
        if (isResolved == true)
        {
            return registrations
                .Where(registration => registration.Status != RegistrationStatus.Pending)
                .OrderByDescending(registration => registration.ResolvedAt)
                .ThenByDescending(registration => registration.Id);
        }

        if (isResolved == false)
        {
            registrations = registrations.Where(registration => registration.Status == RegistrationStatus.Pending);
        }

        return registrations.OrderBy(registration => registration.CreatedAt).ThenBy(registration => registration.Id);
    }
}
