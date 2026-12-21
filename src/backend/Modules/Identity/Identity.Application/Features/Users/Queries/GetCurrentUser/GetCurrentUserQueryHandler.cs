using ErrorOr;
using VyatStat.Identity.Application.Features.Users.Abstractions;
using VyatStat.Kernel.Application;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Identity.Application.Features.Users.Queries.GetCurrentUser;

sealed class GetCurrentUserQueryHandler(ICurrentUser currentUser, IUserAccounts accounts)
    : ICommandHandler<GetCurrentUserQuery, UserDetails>
{
    public async Task<ErrorOr<UserDetails>> Handle(GetCurrentUserQuery query, CancellationToken cancellationToken) =>
        await accounts.GetDetails(currentUser.Id, cancellationToken);
}
