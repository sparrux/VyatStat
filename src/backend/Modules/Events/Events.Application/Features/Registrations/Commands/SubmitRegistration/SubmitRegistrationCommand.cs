using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Events.Application.Features.Registrations.Commands.SubmitRegistration;

/// <summary>Submits an application of the current user and returns its id.</summary>
/// <param name="EventId">The event id.</param>
public sealed record SubmitRegistrationCommand(Guid EventId) : ICommand<Guid>;
