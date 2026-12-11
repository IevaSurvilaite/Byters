namespace LinkSpace.Api.Channels;

/// <summary>Business rules for public channels (FR-3.1, FR-3.2, FR-3.4, FR-3.6, BR-5, BR-6, BR-13, BR-14).</summary>
public interface IChannelService
{
    /// <exception cref="ChannelNameTakenException">The name is already used.</exception>
    Task<ChannelResponse> CreateChannelAsync(
        long currentUserId, CreateChannelRequest request, CancellationToken cancellationToken);

    Task<ChannelPageResponse> ListChannelsAsync(
        long currentUserId, long? afterChannelId, int pageSize, CancellationToken cancellationToken);

    /// <exception cref="ChannelNotFoundException">The channel does not exist.</exception>
    Task<ChannelResponse> GetChannelAsync(long currentUserId, long channelId, CancellationToken cancellationToken);

    /// <exception cref="ChannelNotFoundException">The channel does not exist.</exception>
    Task<ChannelMemberResponse> JoinChannelAsync(long currentUserId, long channelId, CancellationToken cancellationToken);

    /// <exception cref="ChannelNotFoundException">The channel does not exist or the user is not a member.</exception>
    /// <exception cref="OwnerMustTransferException">The user is the owner.</exception>
    Task LeaveChannelAsync(long currentUserId, long channelId, CancellationToken cancellationToken);

    /// <exception cref="ChannelNotFoundException">The channel does not exist.</exception>
    /// <exception cref="NotAChannelMemberException">The current user is not a member.</exception>
    Task<IReadOnlyList<ChannelMemberResponse>> ListMembersAsync(
        long currentUserId, long channelId, CancellationToken cancellationToken);

    /// <exception cref="ChannelNotFoundException">The channel or the user does not exist.</exception>
    /// <exception cref="NotChannelOwnerException">The current user is not the owner.</exception>
    Task<ChannelMembershipResult> AddMemberAsync(
        long currentUserId, long channelId, long userId, CancellationToken cancellationToken);

    /// <exception cref="ChannelNotFoundException">The channel does not exist or the user is not a member.</exception>
    /// <exception cref="NotChannelOwnerException">The current user is not the owner.</exception>
    /// <exception cref="OwnerMustTransferException">The owner tries to remove themselves.</exception>
    Task RemoveMemberAsync(long currentUserId, long channelId, long userId, CancellationToken cancellationToken);

    /// <exception cref="ChannelNotFoundException">The channel does not exist.</exception>
    /// <exception cref="NotChannelOwnerException">The current user is not the owner.</exception>
    /// <exception cref="ChannelValidationException">The new owner is the current owner or not a member.</exception>
    Task<ChannelMemberResponse> TransferOwnershipAsync(
        long currentUserId, long channelId, long newOwnerId, CancellationToken cancellationToken);
}
