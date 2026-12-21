using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Identity.Application.Features.Users.Commands.RegisterUser;

/// <summary>Registers a user by the invite code from the invite link and starts a session. Returns the id of the new user.</summary>
/// <param name="InviteCode">The code from the invite link.</param>
/// <param name="Login">The login, unique ignoring case.</param>
/// <param name="Password">The password.</param>
/// <param name="Nickname">The display name.</param>
/// <param name="Email">The optional email.</param>
public sealed record RegisterUserCommand(
    string InviteCode,
    string Login,
    string Password,
    string Nickname,
    string? Email) : ICommand<Guid>;
