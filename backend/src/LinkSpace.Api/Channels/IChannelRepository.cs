using LinkSpace.Api.Data.Entities;

namespace LinkSpace.Api.Channels;

/// <summary>The only entry point to the database for the channels module.</summary>
public interface IChannelRepository
{
    Task<bool> ChannelExistsAsync(long channelId, CancellationToken cancellationToken);

    Task<bool> UserExistsAsync(long userId, CancellationToken cancellationToken);

    Task<bool> ChannelNameExistsAsync(string normalizedName, CancellationToken cancellationToken);

    /// <exception cref="ChannelNameTakenException">Another channel with this name was created at the same moment.</exception>
    Task<Channel> AddChannelWithOwnerAsync(Channel channel, long ownerId, CancellationToken cancellationToken);

    Task<ChannelResponse?> FindChannelAsync(long channelId, long currentUserId, CancellationToken cancellationToken);

    Task<IReadOnlyList<ChannelResponse>> ListChannelsAsync(
        long currentUserId, long? afterChannelId, int count, CancellationToken cancellationToken);

    Task<ChannelMember?> FindMemberAsync(long channelId, long userId, CancellationToken cancellationToken);

    Task<IReadOnlyList<ChannelMember>> ListMembersAsync(long channelId, CancellationToken cancellationToken);

    /// <exception cref="ChannelMemberAlreadyExistsException">The user is already a member.</exception>
    Task AddMemberAsync(long channelId, long userId, CancellationToken cancellationToken);

    /// <summary>Removes the user only if they are still a regular member (never the owner).</summary>
    /// <returns>False if nothing was removed: the user already left or has just become the owner.</returns>
    Task<bool> RemoveMemberAsync(long channelId, long userId, CancellationToken cancellationToken);

    /// <summary>Swaps the owner and member roles in one transaction.</summary>
    /// <returns>False if the data changed in the meantime and nothing was transferred.</returns>
    Task<bool> TransferOwnershipAsync(
        long channelId, long currentOwnerId, long newOwnerId, CancellationToken cancellationToken);
}
