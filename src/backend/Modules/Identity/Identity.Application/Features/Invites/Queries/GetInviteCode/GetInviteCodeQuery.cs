using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Identity.Application.Features.Invites.Queries.GetInviteCode;

/// <summary>Returns the current registration invite code, to print the invite link again.</summary>
public sealed record GetInviteCodeQuery : ICommand<string>;
