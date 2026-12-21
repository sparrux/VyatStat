using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Identity.Application.Features.Users.Queries.GetCurrentUser;

/// <summary>Returns the signed-in user.</summary>
public sealed record GetCurrentUserQuery : ICommand<UserDetails>;
