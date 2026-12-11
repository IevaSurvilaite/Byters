using LinkSpace.Api.Data.Entities;

namespace LinkSpace.Api.Conversations;

/// <summary>The only entry point to the database for the conversations module.</summary>
public interface IConversationRepository
{
    Task<User?> FindUserAsync(long userId, CancellationToken cancellationToken);

    Task<PrivateConversation?> FindDirectConversationAsync(
        long user1Id, long user2Id, CancellationToken cancellationToken);

    /// <exception cref="DirectConversationAlreadyExistsException">The pair already has a conversation.</exception>
    Task<PrivateConversation> AddDirectConversationAsync(
        long user1Id, long user2Id, CancellationToken cancellationToken);
}
