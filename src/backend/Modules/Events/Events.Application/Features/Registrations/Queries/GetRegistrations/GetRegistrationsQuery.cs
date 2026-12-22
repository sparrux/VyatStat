using VyatStat.Events.Domain.Events;
using VyatStat.Kernel.Application.Pagination;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Events.Application.Features.Registrations.Queries.GetRegistrations;

/// <summary>Lists the applications for an event, the oldest first, for those who may approve them.</summary>
/// <param name="EventId">The event id.</param>
/// <param name="Status">Only applications with this status; all of them if null.</param>
/// <param name="Page">The page number, from 1.</param>
/// <param name="PageSize">The page size.</param>
public sealed record GetRegistrationsQuery(Guid EventId, RegistrationStatus? Status, int Page, int PageSize)
    : ICommand<PagedResult<RegistrationSummary>>, IPagedQuery;
