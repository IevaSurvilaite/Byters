namespace LinkSpace.Api.Conversations;

/// <summary>Business rules for private conversations and the conversation list (FR-2.1 - FR-2.4, BR-4).</summary>
public interface IConversationService
{
    /// <exception cref="ConversationValidationException">The user tries to talk to themselves.</exception>
    /// <exception cref="ConversationUserNotFoundException">The other user does not exist.</exception>
    Task<DirectConversationResult> CreateOrGetDirectConversationAsync(
        long currentUserId, long otherUserId, CancellationToken cancellationToken);

    /// <summary>FR-2.1: finds other users by display name or email (emails are not returned).</summary>
    Task<UserPageResponse> SearchUsersAsync(
        long currentUserId, string query, long? afterUserId, int pageSize, CancellationToken cancellationToken);

    Task<ConversationPageResponse> ListConversationsAsync(
        long currentUserId, int offset, int pageSize, CancellationToken cancellationToken);
}
