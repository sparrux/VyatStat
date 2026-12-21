using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Identity.Application.Features.Users.Commands.ChangePassword;

/// <summary>Changes the password of the signed-in user and ends the user's other sessions.</summary>
/// <param name="CurrentPassword">The current password.</param>
/// <param name="NewPassword">The new password.</param>
public sealed record ChangePasswordCommand(string CurrentPassword, string NewPassword) : ICommand;
