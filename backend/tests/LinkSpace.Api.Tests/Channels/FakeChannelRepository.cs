using LinkSpace.Api.Channels;
using LinkSpace.Api.Data.Entities;

namespace LinkSpace.Api.Tests.Channels;

/// <summary>In-memory repository stub, so the service rules can be tested without a database.</summary>
public sealed class FakeChannelRepository : IChannelRepository
{
    public Dictionary<long, User> Users { get; } = [];
    public List<Channel> Channels { get; } = [];
    public List<ChannelMember> Members { get; } = [];

    /// <summary>Simulates the same user joining from another device at the same moment.</summary>
    public bool SimulateParallelJoin { get; set; }

    public void AddUser(long id, string displayName) =>
        Users[id] = new User
        {
            Id = id,
            Email = $"user{id}@example.com",
            NormalizedEmail = $"user{id}@example.com",
            DisplayName = displayName,
            PasswordHash = "hash",
            PasswordSalt = "salt"
        };

    public Channel AddChannel(string name, long ownerId)
    {
        var channel = new Channel { Id = Channels.Count + 1, Name = name, NormalizedName = name.ToLowerInvariant() };
        Channels.Add(channel);
        AddMemberRow(channel.Id, ownerId, ChannelMemberRole.Owner);
        return channel;
    }

    public void AddMemberRow(long channelId, long userId, ChannelMemberRole role) =>
        Members.Add(new ChannelMember { ChannelId = channelId, UserId = userId, Role = role, User = Users[userId] });

    public Task<bool> ChannelExistsAsync(long channelId, CancellationToken cancellationToken) =>
        Task.FromResult(Channels.Any(channel => channel.Id == channelId));

    public Task<bool> UserExistsAsync(long userId, CancellationToken cancellationToken) =>
        Task.FromResult(Users.ContainsKey(userId));

    public Task<bool> ChannelNameExistsAsync(string normalizedName, CancellationToken cancellationToken) =>
        Task.FromResult(Channels.Any(channel => channel.NormalizedName == normalizedName));

    public Task<Channel> AddChannelWithOwnerAsync(Channel channel, long ownerId, CancellationToken cancellationToken)
    {
        channel.Id = Channels.Count + 1;
        Channels.Add(channel);
        AddMemberRow(channel.Id, ownerId, ChannelMemberRole.Owner);
        return Task.FromResult(channel);
    }

    public Task<ChannelResponse?> FindChannelAsync(
        long channelId, long currentUserId, CancellationToken cancellationToken) =>
        Task.FromResult(Channels
            .Where(channel => channel.Id == channelId)
            .Select(channel => ToResponse(channel, currentUserId))
            .SingleOrDefault());

    public Task<IReadOnlyList<ChannelResponse>> ListChannelsAsync(
        long currentUserId, long? afterChannelId, int count, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ChannelResponse>>(Channels
            .Where(channel => afterChannelId == null || channel.Id > afterChannelId)
            .OrderBy(channel => channel.Id)
            .Take(count)
            .Select(channel => ToResponse(channel, currentUserId))
            .ToList());

    public Task<ChannelMember?> FindMemberAsync(long channelId, long userId, CancellationToken cancellationToken) =>
        Task.FromResult(Members.SingleOrDefault(member =>
            member.ChannelId == channelId && member.UserId == userId));

    public Task<IReadOnlyList<ChannelMember>> ListMembersAsync(long channelId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ChannelMember>>(Members
            .Where(member => member.ChannelId == channelId)
            .OrderByDescending(member => member.Role == ChannelMemberRole.Owner)
            .ThenBy(member => member.JoinedAt)
            .ToList());

    public Task AddMemberAsync(long channelId, long userId, CancellationToken cancellationToken)
    {
        AddMemberRow(channelId, userId, ChannelMemberRole.Member);
        if (SimulateParallelJoin)
        {
            throw new ChannelMemberAlreadyExistsException();
        }

        return Task.CompletedTask;
    }

    public Task RemoveMemberAsync(long channelId, long userId, CancellationToken cancellationToken)
    {
        Members.RemoveAll(member => member.ChannelId == channelId && member.UserId == userId);
        return Task.CompletedTask;
    }

    private ChannelResponse ToResponse(Channel channel, long currentUserId) =>
        new(channel.Id,
            channel.Name,
            channel.Description,
            Members.Count(member => member.ChannelId == channel.Id),
            Members.Any(member => member.ChannelId == channel.Id && member.UserId == currentUserId),
            channel.CreatedAt);
}
