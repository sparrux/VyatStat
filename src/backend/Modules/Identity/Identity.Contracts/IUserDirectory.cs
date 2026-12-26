using VyatStat.Kernel.Application.Pagination;

namespace VyatStat.Identity.Contracts;

/// <summary>What other modules may know about users.</summary>
public interface IUserDirectory
{
    /// <summary>Returns the display names of the users.</summary>
    /// <param name="userIds">The user ids.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    /// <returns>The nicknames by user id; ids of users that do not exist are missing.</returns>
    Task<IReadOnlyDictionary<Guid, string>> GetNicknames(
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken);

    /// <summary>Finds users by a part of the nickname, ordered by the nickname.</summary>
    /// <param name="search">The part of the nickname in any letter case; every user if empty.</param>
    /// <param name="paging">The validated paging parameters.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    /// <returns>The page of users.</returns>
    Task<PagedResult<DirectoryUser>> Find(string? search, IPagedQuery paging, CancellationToken cancellationToken);
}
