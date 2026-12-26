using VyatStat.Kernel.Application.Pagination;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Events.Application.Features.Registrations.Queries.GetRegistrations;

/// <summary>Lists the applications for an event for those who may approve them.</summary>
/// <param name="EventId">The event id.</param>
/// <param name="IsResolved">
/// If false, only the pending applications, the oldest first. If true, only the approved, rejected and cancelled ones, the
/// last resolved first. If null, all of them, the oldest first.
/// </param>
/// <param name="Page">The page number, from 1.</param>
/// <param name="PageSize">The page size.</param>
public sealed record GetRegistrationsQuery(Guid EventId, bool? IsResolved, int Page, int PageSize)
    : ICommand<PagedResult<RegistrationSummary>>, IPagedQuery;
