using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Events.Application.Features.Registrations.Commands.RejectRegistration;

/// <summary>Rejects a pending application.</summary>
/// <param name="EventId">The event id.</param>
/// <param name="RegistrationId">The application id.</param>
public sealed record RejectRegistrationCommand(Guid EventId, Guid RegistrationId) : ICommand;
