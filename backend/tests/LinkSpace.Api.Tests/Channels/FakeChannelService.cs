using LinkSpace.Api.Channels;
using LinkSpace.Api.Conversations;

namespace LinkSpace.Api.Tests.Channels;

/// <summary>Service stub for endpoint tests: returns prepared results or throws a prepared exception.</summary>
public sealed class FakeChannelService : IChannelService
{
    public Exception? ExceptionToThrow { get; set; }
    public ChannelResponse ChannelResult { get; set; } = SampleChannel();
    public ChannelPageResponse PageResult { get; set; } = new([], null);
    public ChannelMemberResponse MemberResult { get; set; } = SampleMember();
    public IReadOnlyList<ChannelMemberResponse> MembersResult { get; set; } = [];
    public bool MemberWasCreated { get; set; }
    public int Calls { get; private set; }
    public long? RequestedUserId { get; private set; }
    public long? RequestedChannelId { get; private set; }
    public long? RequestedAfterChannelId { get; private set; }
    public int? RequestedPageSize { get; private set; }
    public long? RequestedMemberUserId { get; private set; }

    public void Reset()
    {
        ExceptionToThrow = null;
        ChannelResult = SampleChannel();
        PageResult = new ChannelPageResponse([], null);
        MemberResult = SampleMember();
        MembersResult = [];
        MemberWasCreated = false;
        Calls = 0;
        RequestedUserId = null;
        RequestedChannelId = null;
        RequestedAfterChannelId = null;
        RequestedPageSize = null;
        RequestedMemberUserId = null;
    }

    public Task<ChannelResponse> CreateChannelAsync(
        long currentUserId, CreateChannelRequest request, CancellationToken cancellationToken)
    {
        Record(currentUserId, channelId: null);
        return Task.FromResult(ChannelResult);
    }

    public Task<ChannelPageResponse> ListChannelsAsync(
        long currentUserId, long? afterChannelId, int pageSize, CancellationToken cancellationToken)
    {
        Record(currentUserId, channelId: null);
        RequestedAfterChannelId = afterChannelId;
        RequestedPageSize = pageSize;
        return Task.FromResult(PageResult);
    }

    public Task<ChannelResponse> GetChannelAsync(long currentUserId, long channelId, CancellationToken cancellationToken)
    {
        Record(currentUserId, channelId);
        return Task.FromResult(ChannelResult);
    }

    public Task<ChannelMemberResponse> JoinChannelAsync(
        long currentUserId, long channelId, CancellationToken cancellationToken)
    {
        Record(currentUserId, channelId);
        return Task.FromResult(MemberResult);
    }

    public Task LeaveChannelAsync(long currentUserId, long channelId, CancellationToken cancellationToken)
    {
        Record(currentUserId, channelId);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<ChannelMemberResponse>> ListMembersAsync(
        long currentUserId, long channelId, CancellationToken cancellationToken)
    {
        Record(currentUserId, channelId);
        return Task.FromResult(MembersResult);
    }

    public Task<ChannelMembershipResult> AddMemberAsync(
        long currentUserId, long channelId, long userId, CancellationToken cancellationToken)
    {
        Record(currentUserId, channelId);
        RequestedMemberUserId = userId;
        return Task.FromResult(new ChannelMembershipResult(MemberResult, MemberWasCreated));
    }

    public Task RemoveMemberAsync(
        long currentUserId, long channelId, long userId, CancellationToken cancellationToken)
    {
        Record(currentUserId, channelId);
        RequestedMemberUserId = userId;
        return Task.CompletedTask;
    }

    public Task<ChannelMemberResponse> TransferOwnershipAsync(
        long currentUserId, long channelId, long newOwnerId, CancellationToken cancellationToken)
    {
        Record(currentUserId, channelId);
        RequestedMemberUserId = newOwnerId;
        return Task.FromResult(MemberResult);
    }

    private void Record(long currentUserId, long? channelId)
    {
        Calls++;
        RequestedUserId = currentUserId;
        RequestedChannelId = channelId;
        if (ExceptionToThrow is not null)
        {
            throw ExceptionToThrow;
        }
    }

    private static ChannelResponse SampleChannel() =>
        new(5, "Bendras", null, MemberCount: 1, IsMember: true, DateTimeOffset.UtcNow);

    private static ChannelMemberResponse SampleMember() =>
        new(new PublicUserResponse(42, "Alice"), ChannelConstants.Roles.Member, DateTimeOffset.UtcNow);
}
