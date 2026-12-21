using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Identity.Application.Features.Sessions.Commands.LogOutUser;

/// <summary>Ends the session of the current client.</summary>
public sealed record LogOutUserCommand : ICommand;
