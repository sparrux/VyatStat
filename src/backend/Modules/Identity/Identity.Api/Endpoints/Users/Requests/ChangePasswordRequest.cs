namespace VyatStat.Identity.Api.Endpoints.Users.Requests;

/// <summary>The password change form.</summary>
/// <param name="CurrentPassword">The current password.</param>
/// <param name="NewPassword">6–64 characters with an uppercase letter, a digit and a special character.</param>
public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);
