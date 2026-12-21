namespace VyatStat.Identity.Api.Endpoints.Users.Requests;

/// <summary>The registration form.</summary>
/// <param name="InviteCode">The code from the invite link.</param>
/// <param name="Login">6–64 Latin letters, digits, <c>_ . -</c>; unique ignoring case.</param>
/// <param name="Password">6–64 characters with an uppercase letter, a digit and a special character.</param>
/// <param name="Nickname">2–24 Russian or Latin letters, digits, spaces, <c>_ . -</c>.</param>
/// <param name="Email">Optional email.</param>
public sealed record RegisterUserRequest(
    string InviteCode,
    string Login,
    string Password,
    string Nickname,
    string? Email
);
