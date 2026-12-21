namespace VyatStat.Identity.Api.Endpoints.Users.Requests;

/// <summary>The profile form: every field the user may change.</summary>
/// <param name="Nickname">2–24 Russian or Latin letters, digits, spaces, <c>_ . -</c>.</param>
public sealed record UpdateCurrentUserRequest(string Nickname);
