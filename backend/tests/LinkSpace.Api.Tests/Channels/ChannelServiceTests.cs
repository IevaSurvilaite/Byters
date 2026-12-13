using LinkSpace.Api.Channels;
using LinkSpace.Api.Data.Entities;

namespace LinkSpace.Api.Tests.Channels;

/// <summary>Business rules of public channels (FR-3.1, FR-3.2, BR-5, BR-6, BR-13, BR-14).</summary>
public sealed class ChannelServiceTests
{
    private const long Owner = 1;
    private const long Alice = 2;

    private readonly FakeChannelRepository _repository = new();
    private readonly ChannelService _service;

    public ChannelServiceTests()
    {
        _repository.AddUser(Owner, "Owner");
        _repository.AddUser(Alice, "Alice");
        _service = new ChannelService(_repository);
    }

    [Fact]
    public async Task Create_TrimsNameAndMakesCreatorTheOwner()
    {
        var channel = await _service.CreateChannelAsync(
            Owner, new CreateChannelRequest { Name = "  Bendras  " }, CancellationToken.None);

        Assert.Equal("Bendras", channel.Name);
        Assert.Equal(1, channel.MemberCount);
        Assert.True(channel.IsMember);
        Assert.Equal("bendras", _repository.Channels.Single().NormalizedName);
        var owner = Assert.Single(_repository.Members);
        Assert.Equal(Owner, owner.UserId);
        Assert.Equal(ChannelMemberRole.Owner, owner.Role);
    }

    [Theory]
    [InlineData("bendras")]
    [InlineData("BENDRAS")]
    [InlineData("  Bendras ")]
    public async Task Create_RejectsNameThatDiffersOnlyByCaseOrSpaces(string name)
    {
        _repository.AddChannel("Bendras", Owner);

        await Assert.ThrowsAsync<ChannelNameTakenException>(() =>
            _service.CreateChannelAsync(Alice, new CreateChannelRequest { Name = name }, CancellationToken.None));

        Assert.Single(_repository.Channels);
    }

    [Fact]
    public async Task Create_StoresBlankDescriptionAsNull()
    {
        var channel = await _service.CreateChannelAsync(
            Owner, new CreateChannelRequest { Name = "Bendras", Description = "   " }, CancellationToken.None);

        Assert.Null(channel.Description);
    }

    [Fact]
    public async Task List_ReturnsNextCursorOnlyWhileMoreChannelsExist()
    {
        _repository.AddChannel("Pirmas", Owner);
        _repository.AddChannel("Antras", Owner);
        _repository.AddChannel("Trecias", Owner);

        var firstPage = await _service.ListChannelsAsync(Alice, afterChannelId: null, pageSize: 2, CancellationToken.None);
        var secondPage = await _service.ListChannelsAsync(Alice, afterChannelId: 2, pageSize: 2, CancellationToken.None);

        Assert.Equal(new[] { 1L, 2L }, firstPage.Items.Select(channel => channel.Id));
        Assert.Equal("2", firstPage.NextCursor);
        Assert.Equal(new[] { 3L }, secondPage.Items.Select(channel => channel.Id));
        Assert.Null(secondPage.NextCursor);
    }

    [Fact]
    public async Task Get_ThrowsNotFoundForUnknownChannel()
    {
        await Assert.ThrowsAsync<ChannelNotFoundException>(() =>
            _service.GetChannelAsync(Alice, 999, CancellationToken.None));
    }

    [Fact]
    public async Task Join_AddsUserAsRegularMember()
    {
        var channel = _repository.AddChannel("Bendras", Owner);

        var member = await _service.JoinChannelAsync(Alice, channel.Id, CancellationToken.None);

        Assert.Equal(Alice, member.User.Id);
        Assert.Equal(ChannelConstants.Roles.Member, member.Role);
        Assert.Equal(2, _repository.Members.Count);
    }

    [Fact]
    public async Task Join_TwiceKeepsOneMembership()
    {
        var channel = _repository.AddChannel("Bendras", Owner);

        await _service.JoinChannelAsync(Alice, channel.Id, CancellationToken.None);
        await _service.JoinChannelAsync(Alice, channel.Id, CancellationToken.None);

        Assert.Single(_repository.Members, member => member.UserId == Alice);
    }

    [Fact]
    public async Task Join_ReturnsMembershipWhenParallelJoinCreatedIt()
    {
        var channel = _repository.AddChannel("Bendras", Owner);
        _repository.SimulateParallelJoin = true;

        var member = await _service.JoinChannelAsync(Alice, channel.Id, CancellationToken.None);

        Assert.Equal(Alice, member.User.Id);
    }

    [Fact]
    public async Task Join_ThrowsNotFoundForUnknownChannel()
    {
        await Assert.ThrowsAsync<ChannelNotFoundException>(() =>
            _service.JoinChannelAsync(Alice, 999, CancellationToken.None));

        Assert.Empty(_repository.Members);
    }

    [Fact]
    public async Task Leave_RemovesRegularMember()
    {
        var channel = _repository.AddChannel("Bendras", Owner);
        _repository.AddMemberRow(channel.Id, Alice, ChannelMemberRole.Member);

        await _service.LeaveChannelAsync(Alice, channel.Id, CancellationToken.None);

        Assert.DoesNotContain(_repository.Members, member => member.UserId == Alice);
    }

    [Fact]
    public async Task Leave_OwnerCannotLeaveBeforeTransferringOwnership()
    {
        var channel = _repository.AddChannel("Bendras", Owner);

        await Assert.ThrowsAsync<OwnerMustTransferException>(() =>
            _service.LeaveChannelAsync(Owner, channel.Id, CancellationToken.None));

        Assert.Contains(_repository.Members, member => member.UserId == Owner);
    }

    [Fact]
    public async Task Leave_ThrowsNotFoundWhenUserIsNotMember()
    {
        var channel = _repository.AddChannel("Bendras", Owner);

        await Assert.ThrowsAsync<ChannelNotFoundException>(() =>
            _service.LeaveChannelAsync(Alice, channel.Id, CancellationToken.None));
    }
}
