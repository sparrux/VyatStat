using VyatStat.Events.Domain.Events;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Events.Application.Features.Events.Commands.UpdateEvent;

/// <summary>Replaces the information about the event; what may differ depends on its status.</summary>
/// <param name="EventId">The event id.</param>
/// <param name="Name">The name, 3–100 characters.</param>
/// <param name="Description">The description, up to 10,000 characters; may be empty.</param>
/// <param name="Schedule">When the event takes place.</param>
/// <param name="Privacy">Who can see the event once it is published.</param>
/// <param name="RegistrationPolicy">How applications are approved.</param>
public sealed record UpdateEventCommand(
    Guid EventId,
    string Name,
    string Description,
    LocalSchedule Schedule,
    EventPrivacy Privacy,
    EventRegistrationPolicy RegistrationPolicy) : ICommand;
