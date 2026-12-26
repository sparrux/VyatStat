namespace VyatStat.Identity.Contracts;

/// <summary>A user as other modules see them.</summary>
/// <param name="Id">The user id.</param>
/// <param name="Nickname">The current display name; not unique.</param>
public sealed record DirectoryUser(Guid Id, string Nickname);
