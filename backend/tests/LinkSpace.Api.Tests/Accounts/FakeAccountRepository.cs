using LinkSpace.Api.Accounts;

namespace LinkSpace.Api.Tests.Accounts;

/// <summary>Repository stub: records the deletion plans the service makes.</summary>
public sealed class FakeAccountRepository : IAccountRepository
{
    public bool IsActive { get; set; } = true;
    public List<OwnedChannel> OwnedChannels { get; } = [];
    public List<AccountDeletionPlan> Plans { get; } = [];

    /// <summary>Results of the next deletion attempts; false means the data changed meanwhile.</summary>
    public Queue<bool> AttemptResults { get; } = new();

    public Task<bool> IsActiveUserAsync(long userId, CancellationToken cancellationToken) =>
        Task.FromResult(IsActive);

    public Task<IReadOnlyList<OwnedChannel>> ListOwnedChannelsAsync(long userId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<OwnedChannel>>(OwnedChannels.ToList());

    public Task<bool> TryDeleteAccountAsync(AccountDeletionPlan plan, CancellationToken cancellationToken)
    {
        Plans.Add(plan);
        return Task.FromResult(AttemptResults.Count == 0 || AttemptResults.Dequeue());
    }
}
