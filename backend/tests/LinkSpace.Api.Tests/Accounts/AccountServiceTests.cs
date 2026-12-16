using LinkSpace.Api.Accounts;
using LinkSpace.Api.Hubs;

namespace LinkSpace.Api.Tests.Accounts;

/// <summary>Account deletion rules: channel ownership (BR-6) and parallel changes.</summary>
public sealed class AccountServiceTests
{
    private const long User = 1;
    private static readonly DateTimeOffset Now = new(2026, 12, 15, 12, 0, 0, TimeSpan.Zero);

    private readonly FakeAccountRepository _repository = new();
    private readonly UserConnectionRegistry _connections = new();
    private readonly AccountService _service;

    public AccountServiceTests()
    {
        _service = new AccountService(_repository, _connections);
    }

    [Fact]
    public async Task Delete_GivesOwnershipToMemberWhoJoinedFirst()
    {
        _repository.OwnedChannels.Add(new OwnedChannel(10,
        [
            new ChannelMemberInfo(3, Now.AddDays(-1)),
            new ChannelMemberInfo(2, Now.AddDays(-5)),
            new ChannelMemberInfo(4, Now.AddDays(-2))
        ]));

        await _service.DeleteAccountAsync(User, CancellationToken.None);

        var plan = Assert.Single(_repository.Plans);
        var handOver = Assert.Single(plan.HandOvers);
        Assert.Equal(10, handOver.ChannelId);
        Assert.Equal(2, handOver.NewOwnerId);
        Assert.Empty(plan.ChannelsToDelete);
    }

    [Fact]
    public async Task Delete_RemovesOwnedChannelWithoutOtherMembers()
    {
        _repository.OwnedChannels.Add(new OwnedChannel(10, []));
        _repository.OwnedChannels.Add(new OwnedChannel(11, [new ChannelMemberInfo(2, Now)]));

        await _service.DeleteAccountAsync(User, CancellationToken.None);

        var plan = Assert.Single(_repository.Plans);
        Assert.Equal(new[] { 10L }, plan.ChannelsToDelete);
        Assert.Equal(11, Assert.Single(plan.HandOvers).ChannelId);
        Assert.Equal(User, plan.UserId);
    }

    [Fact]
    public async Task Delete_PlansAgainWhenChannelsChangedInTheMeantime()
    {
        _repository.AttemptResults.Enqueue(false);
        _repository.AttemptResults.Enqueue(true);

        await _service.DeleteAccountAsync(User, CancellationToken.None);

        Assert.Equal(2, _repository.Plans.Count);
    }

    [Fact]
    public async Task Delete_FailsAfterTooManyChangedAttempts()
    {
        for (var attempt = 0; attempt < AccountConstants.MaxDeletionAttempts; attempt++)
        {
            _repository.AttemptResults.Enqueue(false);
        }

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _service.DeleteAccountAsync(User, CancellationToken.None));

        Assert.Equal(AccountConstants.MaxDeletionAttempts, _repository.Plans.Count);
    }

    [Fact]
    public async Task Delete_DoesNothingForAlreadyDeletedAccount()
    {
        _repository.IsActive = false;

        await _service.DeleteAccountAsync(User, CancellationToken.None);

        Assert.Empty(_repository.Plans);
    }

    [Fact]
    public async Task Delete_RevokesAllLiveConnectionsAndPreventsReconnects()
    {
        var firstConnectionAborted = false;
        var secondConnectionAborted = false;
        var otherUserConnectionAborted = false;
        Assert.True(_connections.TryRegister(User, "first", () => firstConnectionAborted = true));
        Assert.True(_connections.TryRegister(User, "second", () => secondConnectionAborted = true));
        Assert.True(_connections.TryRegister(2, "other-user", () => otherUserConnectionAborted = true));

        await _service.DeleteAccountAsync(User, CancellationToken.None);

        Assert.True(firstConnectionAborted);
        Assert.True(secondConnectionAborted);
        Assert.False(otherUserConnectionAborted);
        Assert.False(_connections.TryRegister(User, "late", () => { }));
    }
}
