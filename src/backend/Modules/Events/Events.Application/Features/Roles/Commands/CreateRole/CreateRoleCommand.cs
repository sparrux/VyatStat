using VyatStat.Events.Domain.Events;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Events.Application.Features.Roles.Commands.CreateRole;

/// <summary>Creates a custom role in the event and returns its id.</summary>
/// <param name="EventId">The event id.</param>
/// <param name="Name">The name, 1–50 characters, unique in the event.</param>
/// <param name="Permissions">What the role allows; only rights the user has.</param>
public sealed record CreateRoleCommand(Guid EventId, string Name, EventPermissions Permissions) : ICommand<Guid>;
