using VyatStat.Events.Domain.Events;

namespace VyatStat.Events.Application.Features.Registrations.Queries.GetRegistrations;

/// <summary>An application in the list of an event.</summary>
/// <param name="Id">The application id.</param>
/// <param name="UserId">The applicant.</param>
/// <param name="Nickname">The current display name of the applicant.</param>
/// <param name="Status">The status.</param>
/// <param name="CreatedAt">When the application was submitted.</param>
/// <param name="ResolvedAt">When it was approved, rejected or cancelled; null while it is pending.</param>
/// <param name="RejectionReason">Why it was rejected; null for any other status.</param>
public sealed record RegistrationSummary(
    Guid Id,
    Guid UserId,
    string Nickname,
    RegistrationStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ResolvedAt,
    RejectionReason? RejectionReason);
