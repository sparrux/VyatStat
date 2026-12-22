using ErrorOr;
using Microsoft.EntityFrameworkCore;
using VyatStat.Events.Domain.Events;
using VyatStat.Kernel.Application;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Events.Application.Features.Events.Queries.GetEvent;

sealed class GetEventQueryHandler(ICurrentUser currentUser, IEventsDbContext context)
    : ICommandHandler<GetEventQuery, EventDetails>
{
    public async Task<ErrorOr<EventDetails>> Handle(GetEventQuery query, CancellationToken cancellationToken)
    {
        var userId = currentUser.Id;

        var found = await context.Events
            .AsNoTracking()
            .VisibleTo(userId)
            .Where(item => item.Id == query.EventId)
            .Select(item => new
            {
                item.Id,
                item.Name,
                item.Description,
                item.Schedule,
                item.Status,
                item.Privacy,
                item.RegistrationStatus,
                item.RegistrationPolicy,
                item.CreatedAt,
                Roles = item.Actors
                    .Where(actor => actor.UserId == userId)
                    .SelectMany(actor => actor.Roles)
                    .Select(assigned => new UserRole(assigned.Role.Kind, assigned.Role.Permissions))
                    .ToList(),
                OwnRegistration = item.Registrations
                    .Where(registration => registration.UserId == userId)
                    .OrderByDescending(registration => registration.CreatedAt)
                    .ThenByDescending(registration => registration.Id)
                    .Select(registration => new OwnRegistration(
                        registration.Id,
                        registration.Status,
                        registration.CreatedAt,
                        registration.ResolvedAt,
                        registration.RejectionReason))
                    .FirstOrDefault(),
            })
            .FirstOrDefaultAsync(cancellationToken);

        return found is null
            ? EventErrors.NotFound
            : new EventDetails(
                found.Id,
                found.Name,
                found.Description,
                new EventSchedule(found.Schedule.StartsAt, found.Schedule.EndsAt, found.Schedule.TimeZoneId),
                found.Status,
                found.Privacy,
                found.RegistrationStatus,
                found.RegistrationPolicy,
                found.CreatedAt,
                AccessOf(found.Roles),
                found.OwnRegistration);
    }

    static EventAccess AccessOf(List<UserRole> roles)
    {
        return new EventAccess(
            // A member always has a role.
            IsMember: roles.Count > 0,
            IsCreator: roles.Any(role => role.Kind == EventRoleKind.Creator),
            CanEditInfo: Can(permissions => permissions.CanEditInfo),
            CanPublish: Can(permissions => permissions.CanPublish),
            CanCancel: Can(permissions => permissions.CanCancel),
            CanChangeRegistrationStatus: Can(permissions => permissions.CanChangeRegistrationStatus),
            CanManageRegistrations: Can(permissions => permissions.CanManageRegistrations),
            CanAddActors: Can(permissions => permissions.CanAddActors),
            CanRemoveActors: Can(permissions => permissions.CanRemoveActors),
            CanAssignRoles: Can(permissions => permissions.CanAssignRoles),
            CanManageRoles: Can(permissions => permissions.CanManageRoles));

        bool Can(Func<EventPermissions, bool> permission) => roles.Any(role => permission(role.Permissions));
    }

    sealed record UserRole(EventRoleKind Kind, EventPermissions Permissions);
}
