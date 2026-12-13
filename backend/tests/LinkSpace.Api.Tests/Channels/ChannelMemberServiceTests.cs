using LinkSpace.Api.Channels;
using LinkSpace.Api.Data.Entities;

namespace LinkSpace.Api.Tests.Channels;

/// <summary>Business rules of channel member management (FR-3.2, FR-3.4, BR-6, BR-13, BR-14).</summary>
public sealed class ChannelMemberServiceTests
{
    private const long Owner = 1;
    private const long Alice = 2;
    private const long Bob = 3;

    private readonly FakeChannelRepository _repository = new();
    private readonly ChannelService _service;
    private readonly long _channelId;

    public ChannelMemberServiceTests()
    {
        _repository.AddUser(Owner, "Owner");
        _repository.AddUser(Alice, "Alice");
        _repository.AddUser(Bob, "Bob");
        _channelId = _repository.AddChannel("Bendras", Owner).Id;
        _repository.AddMemberRow(_channelId, Alice, ChannelMemberRole.Member);
        _service = new ChannelService(_repository);
    }

    [Fact]
    public async Task ListMembers_RejectsUserWhoIsNotMember()
    {
        await Assert.ThrowsAsync<NotAChannelMemberException>(() =>
            _service.ListMembersAsync(Bob, _channelId, CancellationToken.None));
    }

    [Fact]
    public async Task ListMembers_ReturnsOwnerFirst()
    {
        var members = await _service.ListMembersAsync(Alice, _channelId, CancellationToken.None);

        Assert.Equal(new[] { Owner, Alice }, members.Select(member => member.User.Id));
        Assert.Equal(ChannelConstants.Roles.Owner, members[0].Role);
        Assert.Equal(ChannelConstants.Roles.Member, members[1].Role);
    }

    [Fact]
    public async Task AddMember_AddsUserImmediately()
    {
        var result = await _service.AddMemberAsync(Owner, _channelId, Bob, CancellationToken.None);

        Assert.True(result.WasCreated);
        Assert.Equal(Bob, result.Member.User.Id);
        Assert.Equal(ChannelConstants.Roles.Member, result.Member.Role);
        Assert.Contains(_repository.Members, member => member.UserId == Bob);
    }

    [Fact]
    public async Task AddMember_ExistingMemberChangesNothing()
    {
        var result = await _service.AddMemberAsync(Owner, _channelId, Alice, CancellationToken.None);

        Assert.False(result.WasCreated);
        Assert.Single(_repository.Members, member => member.UserId == Alice);
    }

    [Fact]
    public async Task AddMember_OnlyOwnerCanAdd()
    {
        await Assert.ThrowsAsync<NotChannelOwnerException>(() =>
            _service.AddMemberAsync(Alice, _channelId, Bob, CancellationToken.None));

        Assert.DoesNotContain(_repository.Members, member => member.UserId == Bob);
    }

    [Fact]
    public async Task AddMember_RejectsUnknownUser()
    {
        await Assert.ThrowsAsync<ChannelNotFoundException>(() =>
            _service.AddMemberAsync(Owner, _channelId, 999, CancellationToken.None));
    }

    [Fact]
    public async Task AddMember_RejectsUnknownChannel()
    {
        await Assert.ThrowsAsync<ChannelNotFoundException>(() =>
            _service.AddMemberAsync(Owner, 999, Bob, CancellationToken.None));
    }

    [Fact]
    public async Task RemoveMember_RemovesRegularMember()
    {
        await _service.RemoveMemberAsync(Owner, _channelId, Alice, CancellationToken.None);

        Assert.DoesNotContain(_repository.Members, member => member.UserId == Alice);
    }

    [Fact]
    public async Task RemoveMember_OnlyOwnerCanRemove()
    {
        _repository.AddMemberRow(_channelId, Bob, ChannelMemberRole.Member);

        await Assert.ThrowsAsync<NotChannelOwnerException>(() =>
            _service.RemoveMemberAsync(Alice, _channelId, Bob, CancellationToken.None));

        Assert.Contains(_repository.Members, member => member.UserId == Bob);
    }

    [Fact]
    public async Task RemoveMember_OwnerCannotRemoveThemselves()
    {
        await Assert.ThrowsAsync<OwnerMustTransferException>(() =>
            _service.RemoveMemberAsync(Owner, _channelId, Owner, CancellationToken.None));

        Assert.Contains(_repository.Members, member => member.UserId == Owner);
    }

    [Fact]
    public async Task RemoveMember_ThrowsNotFoundWhenUserIsNotMember()
    {
        await Assert.ThrowsAsync<ChannelNotFoundException>(() =>
            _service.RemoveMemberAsync(Owner, _channelId, Bob, CancellationToken.None));
    }
}
