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
}
