using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Identity.Application.Features.Sessions.Commands.LogInUser;

/// <summary>Starts a session by the login and the password.</summary>
/// <param name="Login">The login in any letter case.</param>
/// <param name="Password">The password.</param>
public sealed record LogInUserCommand(string Login, string Password) : ICommand;
