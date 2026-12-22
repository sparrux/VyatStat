using VyatStat.Identity.Contracts;

namespace VyatStat.IntegrationTests.Events;

// The Identity module is not in the host of these tests; the real directory works in the functional ones.
sealed class FakeUserDirectory : IUserDirectory
{
    public Task<IReadOnlyDictionary<Guid, string>> GetNicknames(
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyDictionary<Guid, string>>(userIds.ToDictionary(id => id, id => id.ToString()));
}
