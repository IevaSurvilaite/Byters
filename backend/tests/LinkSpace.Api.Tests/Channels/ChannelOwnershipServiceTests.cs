using LinkSpace.Api.Channels;
using LinkSpace.Api.Data.Entities;

namespace LinkSpace.Api.Tests.Channels;

/// <summary>Business rules of ownership transfer (FR-3.6, BR-6, BR-13), including parallel requests.</summary>
public sealed class ChannelOwnershipServiceTests
{
    private const long Owner = 1;
    private const long Alice = 2;
    private const long Bob = 3;

    private readonly FakeChannelRepository _repository = new();
    private readonly ChannelService _service;
    private readonly long _channelId;

    public ChannelOwnershipServiceTests()
    {
        _repository.AddUser(Owner, "Owner");
        _repository.AddUser(Alice, "Alice");
        _repository.AddUser(Bob, "Bob");
        _channelId = _repository.AddChannel("Bendras", Owner).Id;
        _repository.AddMemberRow(_channelId, Alice, ChannelMemberRole.Member);
        _service = new ChannelService(_repository);
    }

    [Fact]
    public async Task Transfer_MakesNewOwnerAndKeepsPreviousOwnerAsMember()
    {
        var newOwner = await _service.TransferOwnershipAsync(Owner, _channelId, Alice, CancellationToken.None);

        Assert.Equal(Alice, newOwner.User.Id);
        Assert.Equal(ChannelConstants.Roles.Owner, newOwner.Role);
        Assert.Equal(ChannelMemberRole.Owner, RoleOf(Alice));
        Assert.Equal(ChannelMemberRole.Member, RoleOf(Owner));
        Assert.Single(_repository.Members, member => member.Role == ChannelMemberRole.Owner);
    }

    [Fact]
    public async Task Transfer_OnlyOwnerCanTransfer()
    {
        _repository.AddMemberRow(_channelId, Bob, ChannelMemberRole.Member);

        await Assert.ThrowsAsync<NotChannelOwnerException>(() =>
            _service.TransferOwnershipAsync(Alice, _channelId, Bob, CancellationToken.None));

        Assert.Equal(ChannelMemberRole.Owner, RoleOf(Owner));
    }

    [Fact]
    public async Task Transfer_RejectsTransferToSelf()
    {
        var exception = await Assert.ThrowsAsync<ChannelValidationException>(() =>
            _service.TransferOwnershipAsync(Owner, _channelId, Owner, CancellationToken.None));

        Assert.Equal(ChannelConstants.Fields.UserId, exception.Field);
    }

    [Fact]
    public async Task Transfer_RejectsUserWhoIsNotMember()
    {
        var exception = await Assert.ThrowsAsync<ChannelValidationException>(() =>
            _service.TransferOwnershipAsync(Owner, _channelId, Bob, CancellationToken.None));

        Assert.Equal(ChannelConstants.Fields.UserId, exception.Field);
        Assert.Equal(ChannelMemberRole.Owner, RoleOf(Owner));
    }

    [Fact]
    public async Task Transfer_ThrowsNotFoundForUnknownChannel()
    {
        await Assert.ThrowsAsync<ChannelNotFoundException>(() =>
            _service.TransferOwnershipAsync(Owner, 999, Alice, CancellationToken.None));
    }

    [Fact]
    public async Task Transfer_ReturnsForbiddenWhenParallelTransferWasFirst()
    {
        // The owner sends two transfers at once: to Bob (finishes first) and to Alice.
        _repository.AddMemberRow(_channelId, Bob, ChannelMemberRole.Member);
        _repository.BeforeTransfer = () =>
        {
            _repository.Members.Single(member => member.UserId == Owner).Role = ChannelMemberRole.Member;
            _repository.Members.Single(member => member.UserId == Bob).Role = ChannelMemberRole.Owner;
        };

        await Assert.ThrowsAsync<NotChannelOwnerException>(() =>
            _service.TransferOwnershipAsync(Owner, _channelId, Alice, CancellationToken.None));

        Assert.Equal(ChannelMemberRole.Owner, RoleOf(Bob));
        Assert.Equal(ChannelMemberRole.Member, RoleOf(Alice));
        Assert.Single(_repository.Members, member => member.Role == ChannelMemberRole.Owner);
    }

    [Fact]
    public async Task Transfer_ReturnsValidationErrorWhenNewOwnerLeftInTheMeantime()
    {
        _repository.BeforeTransfer = () => _repository.Members.RemoveAll(member => member.UserId == Alice);

        var exception = await Assert.ThrowsAsync<ChannelValidationException>(() =>
            _service.TransferOwnershipAsync(Owner, _channelId, Alice, CancellationToken.None));

        Assert.Equal(ChannelConstants.Fields.UserId, exception.Field);
        Assert.Equal(ChannelMemberRole.Owner, RoleOf(Owner));
    }

    [Fact]
    public async Task Leave_PreviousOwnerCanLeaveAfterTransfer()
    {
        await _service.TransferOwnershipAsync(Owner, _channelId, Alice, CancellationToken.None);

        await _service.LeaveChannelAsync(Owner, _channelId, CancellationToken.None);

        Assert.DoesNotContain(_repository.Members, member => member.UserId == Owner);
    }

    [Fact]
    public async Task Leave_MemberWhoJustBecameOwnerIsNotRemoved()
    {
        // Alice presses "leave" while the owner transfers ownership to her at the same moment.
        _repository.BeforeRemoveMember = SwapOwnerAndAlice;

        await Assert.ThrowsAsync<OwnerMustTransferException>(() =>
            _service.LeaveChannelAsync(Alice, _channelId, CancellationToken.None));

        Assert.Equal(ChannelMemberRole.Owner, RoleOf(Alice));
        Assert.Single(_repository.Members, member => member.Role == ChannelMemberRole.Owner);
    }

    [Fact]
    public async Task RemoveMember_MemberWhoJustBecameOwnerIsNotRemoved()
    {
        // The owner removes Alice while ownership is being transferred to her at the same moment.
        _repository.BeforeRemoveMember = SwapOwnerAndAlice;

        await Assert.ThrowsAsync<OwnerMustTransferException>(() =>
            _service.RemoveMemberAsync(Owner, _channelId, Alice, CancellationToken.None));

        Assert.Equal(ChannelMemberRole.Owner, RoleOf(Alice));
    }

    private void SwapOwnerAndAlice()
    {
        _repository.Members.Single(member => member.UserId == Owner).Role = ChannelMemberRole.Member;
        _repository.Members.Single(member => member.UserId == Alice).Role = ChannelMemberRole.Owner;
    }

    private ChannelMemberRole RoleOf(long userId) =>
        _repository.Members.Single(member => member.UserId == userId).Role;
}
