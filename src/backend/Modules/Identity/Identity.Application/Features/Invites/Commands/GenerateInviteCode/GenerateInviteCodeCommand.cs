using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Identity.Application.Features.Invites.Commands.GenerateInviteCode;

/// <summary>Generates a new registration invite code; the old code stops working. Returns the new code.</summary>
public sealed record GenerateInviteCodeCommand : ICommand<string>;
