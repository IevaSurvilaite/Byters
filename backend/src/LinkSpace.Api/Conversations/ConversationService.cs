using LinkSpace.Api.Data.Entities;
using static LinkSpace.Api.Conversations.ConversationConstants;

namespace LinkSpace.Api.Conversations;

public sealed class ConversationService(IConversationRepository repository) : IConversationService
{
    public async Task<DirectConversationResult> CreateOrGetDirectConversationAsync(
        long currentUserId, long otherUserId, CancellationToken cancellationToken)
    {
        // BR-4: a private conversation always has exactly two different people.
        if (currentUserId == otherUserId)
        {
            throw new ConversationValidationException(
                JsonFields.UserId, Messages.CannotStartConversationWithSelf);
        }

        var otherUser = await repository.FindUserAsync(otherUserId, cancellationToken)
            ?? throw new ConversationUserNotFoundException();

        // FR-2.2: the pair is always stored with the smaller ID first,
        // so "A writes to B" and "B writes to A" find the same conversation.
        var user1Id = Math.Min(currentUserId, otherUserId);
        var user2Id = Math.Max(currentUserId, otherUserId);

        var existing = await repository.FindDirectConversationAsync(user1Id, user2Id, cancellationToken);
        if (existing is not null)
        {
            return new DirectConversationResult(ToResponse(existing, otherUser), WasCreated: false);
        }

        try
        {
            var created = await repository.AddDirectConversationAsync(user1Id, user2Id, cancellationToken);
            return new DirectConversationResult(ToResponse(created, otherUser), WasCreated: true);
        }
        catch (DirectConversationAlreadyExistsException)
        {
            // Both users pressed "write" at the same moment: return the conversation the other request created.
            var createdByOtherRequest = await repository.FindDirectConversationAsync(user1Id, user2Id, cancellationToken)
                ?? throw new InvalidOperationException();
            return new DirectConversationResult(ToResponse(createdByOtherRequest, otherUser), WasCreated: false);
        }
    }

    private static DirectConversationResponse ToResponse(PrivateConversation conversation, User otherUser) =>
        new(conversation.Id,
            new PublicUserResponse(otherUser.Id, otherUser.DisplayName),
            conversation.CreatedAt);
}
