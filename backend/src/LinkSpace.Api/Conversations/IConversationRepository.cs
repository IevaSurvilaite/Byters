using LinkSpace.Api.Data.Entities;

namespace LinkSpace.Api.Conversations;

/// <summary>The only entry point to the database for the conversations module.</summary>
public interface IConversationRepository
{
    Task<User?> FindUserAsync(long userId, CancellationToken cancellationToken);

    /// <summary>
    /// Verified, not deleted users other than the current one whose display name or email contains the query,
    /// ordered by ID and starting after <paramref name="afterUserId"/>.
    /// </summary>
    Task<IReadOnlyList<PublicUserResponse>> SearchUsersAsync(
        long currentUserId, string query, long? afterUserId, int count, CancellationToken cancellationToken);

    Task<PrivateConversation?> FindDirectConversationAsync(
        long user1Id, long user2Id, CancellationToken cancellationToken);

    Task<IReadOnlyList<DirectConversationRow>> ListDirectConversationsAsync(
        long userId, CancellationToken cancellationToken);

    Task<IReadOnlyList<ChannelConversationRow>> ListChannelConversationsAsync(
        long userId, CancellationToken cancellationToken);

    /// <summary>Loads messages (with their senders) by ID, used for the last message in the list.</summary>
    Task<IReadOnlyList<Message>> FindMessagesAsync(
        IReadOnlyCollection<long> messageIds, CancellationToken cancellationToken);

    /// <exception cref="DirectConversationAlreadyExistsException">The pair already has a conversation.</exception>
    Task<PrivateConversation> AddDirectConversationAsync(
        long user1Id, long user2Id, CancellationToken cancellationToken);
}
