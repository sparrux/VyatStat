using Microsoft.EntityFrameworkCore;
using VyatStat.Identity.Application.Features.Users.Abstractions;
using VyatStat.Identity.Contracts;
using VyatStat.Identity.Infrastructure.Persistence;
using VyatStat.Kernel.Application.Pagination;

namespace VyatStat.Identity.Infrastructure.Services;

sealed class UserDirectory(IdentityModuleDbContext context, IUserAccounts accounts) : IUserDirectory
{
    public async Task<IReadOnlyDictionary<Guid, string>> GetNicknames(
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken) =>
        await context.Users
            .Where(user => userIds.Contains(user.Id) && user.Nickname != null)
            .Select(user => new { user.Id, user.Nickname })
            .ToDictionaryAsync(user => user.Id, user => user.Nickname!, cancellationToken);

    public async Task<PagedResult<DirectoryUser>> Find(
        string? search,
        IPagedQuery paging,
        CancellationToken cancellationToken)
    {
        var page = await accounts.Find(search, paging, cancellationToken);

        return new PagedResult<DirectoryUser>(
            [.. page.Items.Select(user => new DirectoryUser(user.Id, user.Nickname))],
            page.Page,
            page.PageSize,
            page.TotalCount);
    }
}
