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

    public async Task<ConversationPageResponse> ListConversationsAsync(
        long currentUserId, int offset, int pageSize, CancellationToken cancellationToken)
    {
        var directRows = await repository.ListDirectConversationsAsync(currentUserId, cancellationToken);
        var channelRows = await repository.ListChannelConversationsAsync(currentUserId, cancellationToken);

        var entries = directRows.Select(row => new ConversationListEntry(
                new DirectConversationResponse(
                    row.Id, new PublicUserResponse(row.OtherUserId, row.OtherUserDisplayName), row.CreatedAt),
                row.LastMessageAt,
                row.CreatedAt))
            .Concat(channelRows.Select(row => new ConversationListEntry(
                new ChannelConversationResponse(row.ChannelId, row.Name, row.CreatedAt),
                row.LastMessageAt,
                row.CreatedAt)));

        // FR-2.4: newest message first; conversations without messages go last (newest created first).
        var ordered = entries
            .OrderBy(entry => entry.LastMessageAt is null)
            .ThenByDescending(entry => entry.LastMessageAt)
            .ThenByDescending(entry => entry.CreatedAt)
            .Select(entry => entry.Item);

        // One extra item is read only to know whether another page exists.
        var page = ordered.Skip(offset).Take(pageSize + 1).ToList();
        if (page.Count <= pageSize)
        {
            return new ConversationPageResponse(page, NextCursor: null);
        }

        page.RemoveAt(pageSize);
        return new ConversationPageResponse(page, (offset + pageSize).ToString());
    }

    /// <summary>A list item together with the values used to sort the list.</summary>
    private sealed record ConversationListEntry(object Item, DateTimeOffset? LastMessageAt, DateTimeOffset CreatedAt);

    private static DirectConversationResponse ToResponse(PrivateConversation conversation, User otherUser) =>
        new(conversation.Id,
            new PublicUserResponse(otherUser.Id, otherUser.DisplayName),
            conversation.CreatedAt);
}
