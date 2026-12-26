using ErrorOr;
using VyatStat.Identity.Application.Features.Users.Abstractions;
using VyatStat.Kernel.Application;

namespace VyatStat.Identity.Application.Features.Users;

sealed class NicknameCheck(ICurrentUser currentUser, IUserAccounts accounts) : INicknameCheck
{
    public async Task<ErrorOr<Success>> Check(CancellationToken cancellationToken) =>
        await accounts.HasNickname(currentUser.Id, cancellationToken)
            ? Result.Success
            : UserErrors.NicknameNotGiven;
}
