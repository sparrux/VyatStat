namespace VyatStat.Events.Application.Features.Members.Queries.GetCandidates;

/// <summary>A user in the search for new members.</summary>
/// <param name="UserId">The user.</param>
/// <param name="Nickname">The current display name; not unique.</param>
/// <param name="IsMember">The user is already a member of the event.</param>
public sealed record CandidateSummary(Guid UserId, string Nickname, bool IsMember);
