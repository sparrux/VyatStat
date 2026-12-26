using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Identity.Application.Features.Users.Commands.ResetPassword;

/// <summary>
/// Gives a user who forgot the password a new random one, ends every session of the user and removes the lockout.
/// Returns the new password. It checks no permissions: only the CLI on the server runs it, no endpoint does.
/// </summary>
/// <param name="Login">The login of the user, in any letter case.</param>
public sealed record ResetPasswordCommand(string Login) : ICommand<string>;
