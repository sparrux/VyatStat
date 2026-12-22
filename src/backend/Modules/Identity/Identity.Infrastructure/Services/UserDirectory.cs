using Microsoft.EntityFrameworkCore;
using VyatStat.Identity.Contracts;
using VyatStat.Identity.Infrastructure.Persistence;

namespace VyatStat.Identity.Infrastructure.Services;

sealed class UserDirectory(IdentityModuleDbContext context) : IUserDirectory
{
    public async Task<IReadOnlyDictionary<Guid, string>> GetNicknames(
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken) =>
        await context.Users
            .Where(user => userIds.Contains(user.Id))
            .Select(user => new { user.Id, user.Nickname })
            .ToDictionaryAsync(user => user.Id, user => user.Nickname, cancellationToken);
}
