using LinkSpace.Api.Data.Entities;
using LinkSpace.Api.Messaging;

namespace LinkSpace.Api.Tests.Messages;

internal sealed class FakeMessageRepository : IMessageRepository
{
    private readonly Dictionary<long, User> _users = [];
    private readonly Dictionary<long, (long User1Id, long User2Id)> _conversations = [];
    private readonly Dictionary<long, HashSet<long>> _channels = [];
    private readonly List<Message> _messages = [];
    private long _nextMessageId = 1;
    private long _nextAttachmentId = 1;

    public void AddUser(long id, string displayName) =>
        _users[id] = new User
        {
            Id = id,
            Email = $"{id}@example.test",
            NormalizedEmail = $"{id}@EXAMPLE.TEST",
            DisplayName = displayName,
            PasswordHash = "hash",
            PasswordSalt = "salt"
        };

    public void AddConversation(long id, long user1Id, long user2Id) =>
        _conversations[id] = (user1Id, user2Id);

    public void AddChannel(long id, params long[] memberIds) =>
        _channels[id] = [.. memberIds];

    public IReadOnlyList<Message> Messages => _messages;

    public Task<MessageTargetAccess> CheckAccessAsync(
        MessageTarget target, long currentUserId, CancellationToken cancellationToken)
    {
        if (target.ConversationId is { } conversationId)
        {
            if (!_conversations.TryGetValue(conversationId, out var conversation))
            {
                return Task.FromResult(MessageTargetAccess.NotFound);
            }

            return Task.FromResult(
                conversation.User1Id == currentUserId || conversation.User2Id == currentUserId
                    ? MessageTargetAccess.Allowed
                    : MessageTargetAccess.Forbidden);
        }

        if (!_channels.TryGetValue(target.ChannelId!.Value, out var members))
        {
            return Task.FromResult(MessageTargetAccess.NotFound);
        }

        return Task.FromResult(
            members.Contains(currentUserId)
                ? MessageTargetAccess.Allowed
                : MessageTargetAccess.Forbidden);
    }

    public Task<MessageWriteResult> AddAsync(
        long senderId,
        MessageTarget target,
        Guid clientMessageId,
        string? content,
        NewAttachmentMetadata? attachment,
        CancellationToken cancellationToken)
    {
        var existing = _messages.SingleOrDefault(message =>
            message.SenderId == senderId && message.ClientMessageId == clientMessageId);
        if (existing is not null)
        {
            if (!target.Matches(existing))
            {
                throw new ClientMessageIdConflictException(
                    MessageConstants.Messages.ClientMessageIdConflict);
            }

            return Task.FromResult(new MessageWriteResult(existing, WasCreated: false));
        }

        var sequence = _messages
            .Where(target.Matches)
            .Select(message => message.SequenceNo)
            .DefaultIfEmpty()
            .Max() + 1;
        var message = new Message
        {
            Id = _nextMessageId++,
            SenderId = senderId,
            PrivateConversationId = target.ConversationId,
            ChannelId = target.ChannelId,
            ClientMessageId = clientMessageId,
            SequenceNo = sequence,
            Content = content,
            Sender = _users[senderId]
        };
        if (attachment is not null)
        {
            message.Attachment = new FileAttachment
            {
                Id = _nextAttachmentId++,
                MessageId = message.Id,
                FileName = attachment.FileName,
                SizeBytes = attachment.SizeBytes,
                ContentType = attachment.ContentType,
                StorageKey = attachment.StorageKey,
                Message = message
            };
        }

        _messages.Add(message);
        return Task.FromResult(new MessageWriteResult(message, WasCreated: true));
    }

    public Task<IReadOnlyList<Message>> ListAsync(
        MessageTarget target,
        long? beforeSequence,
        long? afterSequence,
        int count,
        CancellationToken cancellationToken)
    {
        var messages = _messages.Where(target.Matches);
        if (beforeSequence is { } before)
        {
            messages = messages.Where(message => message.SequenceNo < before)
                .OrderByDescending(message => message.SequenceNo);
        }
        else if (afterSequence is { } after)
        {
            messages = messages.Where(message => message.SequenceNo > after)
                .OrderBy(message => message.SequenceNo);
        }
        else
        {
            messages = messages.OrderByDescending(message => message.SequenceNo);
        }

        return Task.FromResult<IReadOnlyList<Message>>(messages.Take(count).ToList());
    }

    public Task<Message?> FindByIdAsync(long messageId, CancellationToken cancellationToken) =>
        Task.FromResult(_messages.SingleOrDefault(message => message.Id == messageId));

    public Task<FileAttachment?> FindAttachmentByIdAsync(
        long attachmentId, CancellationToken cancellationToken) =>
        Task.FromResult(_messages.Select(message => message.Attachment)
            .SingleOrDefault(attachment => attachment?.Id == attachmentId));

    public Task<int> UpdateContentAsync(
        long messageId, string content, DateTimeOffset editedAt, CancellationToken cancellationToken)
    {
        var message = _messages.SingleOrDefault(candidate => candidate.Id == messageId);
        if (message is null || message.DeletedAt is not null)
        {
            return Task.FromResult(0);
        }

        message.Content = content;
        message.EditedAt = editedAt;
        return Task.FromResult(1);
    }

    public Task<int> SoftDeleteAsync(
        long messageId, DateTimeOffset deletedAt, CancellationToken cancellationToken)
    {
        var message = _messages.SingleOrDefault(candidate => candidate.Id == messageId);
        if (message is null || message.DeletedAt is not null)
        {
            return Task.FromResult(0);
        }

        message.Content = null;
        message.DeletedAt = deletedAt;
        return Task.FromResult(1);
    }

    public Task<IReadOnlyList<long>> ListRecipientIdsAsync(
        MessageTarget target, CancellationToken cancellationToken)
    {
        IReadOnlyList<long> recipients = target.ConversationId is { } conversationId
            ? [_conversations[conversationId].User1Id, _conversations[conversationId].User2Id]
            : _channels[target.ChannelId!.Value].Order().ToList();
        return Task.FromResult(recipients);
    }
}
