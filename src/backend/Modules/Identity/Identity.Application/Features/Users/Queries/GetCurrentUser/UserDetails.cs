namespace VyatStat.Identity.Application.Features.Users.Queries.GetCurrentUser;

/// <summary>The user's own data.</summary>
/// <param name="Id">The user id.</param>
/// <param name="Login">The login.</param>
/// <param name="Nickname">The display name; <c>null</c> until the user gives it after the registration.</param>
/// <param name="Email">The email, if the user gave one.</param>
public sealed record UserDetails(Guid Id, string Login, string? Nickname, string? Email);
