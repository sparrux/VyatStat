namespace VyatStat.Identity.Api.Endpoints.Sessions.Requests;

/// <summary>The login form.</summary>
/// <param name="Login">The login in any letter case.</param>
/// <param name="Password">The password.</param>
public sealed record LogInUserRequest(string Login, string Password);
