namespace LinkSpace.Api.Conversations;

/// <summary>Business rules for private conversations (FR-2.1 - FR-2.3, BR-4).</summary>
public interface IConversationService
{
    /// <exception cref="ConversationValidationException">The user tries to talk to themselves.</exception>
    /// <exception cref="ConversationUserNotFoundException">The other user does not exist.</exception>
    Task<DirectConversationResult> CreateOrGetDirectConversationAsync(
        long currentUserId, long otherUserId, CancellationToken cancellationToken);
}
