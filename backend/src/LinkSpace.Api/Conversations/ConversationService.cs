using LinkSpace.Api.Data.Entities;
using LinkSpace.Api.Messaging;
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

    public async Task<UserPageResponse> SearchUsersAsync(
        long currentUserId, string query, long? afterUserId, int pageSize, CancellationToken cancellationToken)
    {
        // FR-2.1: the current user is never in the results, since a conversation with oneself is not allowed.
        // One extra user is read only to know whether another page exists.
        var users = await repository.SearchUsersAsync(
            currentUserId, query.Trim(), afterUserId, pageSize + 1, cancellationToken);
        if (users.Count <= pageSize)
        {
            return new UserPageResponse(users, NextCursor: null);
        }

        var page = users.Take(pageSize).ToList();
        return new UserPageResponse(page, page[^1].Id.ToString());
    }

    public async Task<ConversationPageResponse> ListConversationsAsync(
        long currentUserId, int offset, int pageSize, CancellationToken cancellationToken)
    {
        var directRows = await repository.ListDirectConversationsAsync(currentUserId, cancellationToken);
        var channelRows = await repository.ListChannelConversationsAsync(currentUserId, cancellationToken);

        var entries = directRows
            .Select(row => new ConversationListEntry(row, row.LastMessageAt, row.CreatedAt, row.LastMessageId))
            .Concat(channelRows.Select(row =>
                new ConversationListEntry(row, row.LastMessageAt, row.CreatedAt, row.LastMessageId)));

        // FR-2.4: newest message first; conversations without messages go last (newest created first).
        var ordered = entries
            .OrderBy(entry => entry.LastMessageAt is null)
            .ThenByDescending(entry => entry.LastMessageAt)
            .ThenByDescending(entry => entry.CreatedAt);

        // One extra item is read only to know whether another page exists.
        var page = ordered.Skip(offset).Take(pageSize + 1).ToList();
        var nextCursor = page.Count > pageSize ? (offset + pageSize).ToString() : null;
        if (nextCursor is not null)
        {
            page.RemoveAt(pageSize);
        }

        // Last messages are loaded only for the conversations on this page, in one query.
        var lastMessageIds = page
            .Where(entry => entry.LastMessageId is not null)
            .Select(entry => entry.LastMessageId!.Value)
            .ToList();
        var lastMessages = (await repository.FindMessagesAsync(lastMessageIds, cancellationToken))
            .ToDictionary(message => message.Id);

        var items = page
            .Select(entry => ToListItem(entry, lastMessages))
            .ToList();
        return new ConversationPageResponse(items, nextCursor);
    }

    /// <summary>A database row together with the values used to sort the list.</summary>
    private sealed record ConversationListEntry(
        object Row, DateTimeOffset? LastMessageAt, DateTimeOffset CreatedAt, long? LastMessageId);

    private static object ToListItem(ConversationListEntry entry, Dictionary<long, Message> lastMessages)
    {
        var lastMessage = entry.LastMessageId is { } id && lastMessages.TryGetValue(id, out var message)
            ? MessageResponse.From(message)
            : null;

        return entry.Row switch
        {
            DirectConversationRow direct => new DirectConversationResponse(
                direct.Id,
                new PublicUserResponse(direct.OtherUserId, direct.OtherUserDisplayName),
                direct.CreatedAt) { LastMessage = lastMessage },
            ChannelConversationRow channel => new ChannelConversationResponse(
                channel.ChannelId, channel.Name, channel.CreatedAt) { LastMessage = lastMessage },
            _ => throw new InvalidOperationException()
        };
    }

    private static DirectConversationResponse ToResponse(PrivateConversation conversation, User otherUser) =>
        new(conversation.Id,
            new PublicUserResponse(otherUser.Id, otherUser.DisplayName),
            conversation.CreatedAt);
}
