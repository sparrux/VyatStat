using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Events.Application.Features.Registrations.Commands.CloseRegistration;

/// <summary>Stops accepting new applications.</summary>
/// <param name="EventId">The event id.</param>
public sealed record CloseRegistrationCommand(Guid EventId) : ICommand;
