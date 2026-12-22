using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Events.Application.Features.Registrations.Commands.CancelRegistration;

/// <summary>Withdraws a pending application of the current user.</summary>
/// <param name="EventId">The event id.</param>
/// <param name="RegistrationId">The application id.</param>
public sealed record CancelRegistrationCommand(Guid EventId, Guid RegistrationId) : ICommand;
