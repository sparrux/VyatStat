using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Events.Application.Features.Registrations.Commands.OpenRegistration;

/// <summary>Starts accepting applications for a published event.</summary>
/// <param name="EventId">The event id.</param>
public sealed record OpenRegistrationCommand(Guid EventId) : ICommand;
