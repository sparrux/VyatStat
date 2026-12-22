using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Events.Application.Features.Registrations.Commands.ApproveRegistration;

/// <summary>Approves a pending application: the applicant becomes a participant.</summary>
/// <param name="EventId">The event id.</param>
/// <param name="RegistrationId">The application id.</param>
public sealed record ApproveRegistrationCommand(Guid EventId, Guid RegistrationId) : ICommand;
