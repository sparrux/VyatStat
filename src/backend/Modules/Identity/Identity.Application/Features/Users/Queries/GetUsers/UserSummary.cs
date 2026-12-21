namespace VyatStat.Identity.Application.Features.Users.Queries.GetUsers;

/// <summary>A user in the search results. The login is private, so it is not here.</summary>
/// <param name="Id">The user id.</param>
/// <param name="Nickname">The display name; not unique.</param>
public sealed record UserSummary(Guid Id, string Nickname);
