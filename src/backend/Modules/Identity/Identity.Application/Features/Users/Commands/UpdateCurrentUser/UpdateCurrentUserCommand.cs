using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Identity.Application.Features.Users.Commands.UpdateCurrentUser;

/// <summary>Changes the data of the signed-in user.</summary>
/// <param name="Nickname">The new display name.</param>
public sealed record UpdateCurrentUserCommand(string Nickname) : ICommand;
