namespace LinkSpace.Api.Conversations;

/// <summary>Business rules for private conversations and the conversation list (FR-2.1 - FR-2.4, BR-4).</summary>
public interface IConversationService
{
    /// <exception cref="ConversationValidationException">The user tries to talk to themselves.</exception>
    /// <exception cref="ConversationUserNotFoundException">The other user does not exist.</exception>
    Task<DirectConversationResult> CreateOrGetDirectConversationAsync(
        long currentUserId, long otherUserId, CancellationToken cancellationToken);

    Task<ConversationPageResponse> ListConversationsAsync(
        long currentUserId, int offset, int pageSize, CancellationToken cancellationToken);
}
