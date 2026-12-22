using VyatStat.Events.Domain.Events;

namespace VyatStat.Events.Application.Features.Members.Queries.GetMembers;

/// <summary>A member in the list of an event.</summary>
/// <param name="Id">The member id.</param>
/// <param name="UserId">The user.</param>
/// <param name="Nickname">The current display name of the user.</param>
/// <param name="JoinedAt">When the user became a member.</param>
/// <param name="Roles">The roles, the built-in ones first; never empty.</param>
public sealed record MemberSummary(
    Guid Id,
    Guid UserId,
    string Nickname,
    DateTimeOffset JoinedAt,
    IReadOnlyList<MemberRole> Roles);

/// <summary>A role of a member.</summary>
/// <param name="Id">The role id.</param>
/// <param name="Name">The name; for a built-in role the client shows its own text for the kind.</param>
/// <param name="Kind">Which built-in role it is, or a custom one.</param>
public sealed record MemberRole(Guid Id, string Name, EventRoleKind Kind);
