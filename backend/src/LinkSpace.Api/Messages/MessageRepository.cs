using LinkSpace.Api.Data;
using LinkSpace.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace LinkSpace.Api.Messaging;

public sealed class MessageRepository(AppDbContext db) : IMessageRepository
{
    public async Task<MessageTargetAccess> CheckAccessAsync(
        MessageTarget target, long currentUserId, CancellationToken cancellationToken)
    {
        if (target.ConversationId is { } conversationId)
        {
            var conversation = await db.PrivateConversations.AsNoTracking()
                .Where(candidate => candidate.Id == conversationId)
                .Select(candidate => new { candidate.User1Id, candidate.User2Id })
                .SingleOrDefaultAsync(cancellationToken);

            if (conversation is null)
            {
                return MessageTargetAccess.NotFound;
            }

            return conversation.User1Id == currentUserId || conversation.User2Id == currentUserId
                ? MessageTargetAccess.Allowed
                : MessageTargetAccess.Forbidden;
        }

        var channelExists = await db.Channels.AsNoTracking()
            .AnyAsync(channel => channel.Id == target.ChannelId, cancellationToken);
        if (!channelExists)
        {
            return MessageTargetAccess.NotFound;
        }

        return await db.ChannelMembers.AsNoTracking()
            .AnyAsync(member =>
                member.ChannelId == target.ChannelId && member.UserId == currentUserId,
                cancellationToken)
            ? MessageTargetAccess.Allowed
            : MessageTargetAccess.Forbidden;
    }

    public async Task<MessageWriteResult> AddAsync(
        long senderId,
        MessageTarget target,
        Guid clientMessageId,
        string? content,
        NewAttachmentMetadata? attachment,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await LockTargetAsync(target, cancellationToken);

        EnsureAccess(
            await CheckAccessAsync(target, senderId, cancellationToken),
            target);

        var existing = await FindByClientMessageIdAsync(senderId, clientMessageId, cancellationToken);
        if (existing is not null)
        {
            EnsureSameTarget(existing, target);
            await transaction.CommitAsync(cancellationToken);
            return new MessageWriteResult(existing, WasCreated: false);
        }

        var latestSequence = target.ConversationId is { } privateConversationId
            ? await db.Messages.Where(message => message.PrivateConversationId == privateConversationId)
                .Select(message => (long?)message.SequenceNo)
                .MaxAsync(cancellationToken)
            : await db.Messages.Where(message => message.ChannelId == target.ChannelId)
                .Select(message => (long?)message.SequenceNo)
                .MaxAsync(cancellationToken);

        var message = new Message
        {
            SenderId = senderId,
            PrivateConversationId = target.ConversationId,
            ChannelId = target.ChannelId,
            ClientMessageId = clientMessageId,
            SequenceNo = (latestSequence ?? 0) + 1,
            Content = content,
            Attachment = attachment is null
                ? null
                : new FileAttachment
                {
                    FileName = attachment.FileName,
                    SizeBytes = attachment.SizeBytes,
                    ContentType = attachment.ContentType,
                    StorageKey = attachment.StorageKey
                }
        };
        db.Messages.Add(message);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            var savedMessage = await FindByIdAsync(message.Id, cancellationToken)
                ?? throw new InvalidOperationException();
            await transaction.CommitAsync(cancellationToken);
            return new MessageWriteResult(savedMessage, WasCreated: true);
        }
        catch (DbUpdateException exception) when (IsClientMessageIdConflict(exception))
        {
            await transaction.RollbackAsync(cancellationToken);
            db.ChangeTracker.Clear();

            existing = await FindByClientMessageIdAsync(senderId, clientMessageId, cancellationToken);
            if (existing is null)
            {
                throw;
            }

            EnsureSameTarget(existing, target);
            return new MessageWriteResult(existing, WasCreated: false);
        }
    }

    public async Task<IReadOnlyList<Message>> ListAsync(
        MessageTarget target,
        long? beforeSequence,
        long? afterSequence,
        int count,
        CancellationToken cancellationToken)
    {
        var messages = QueryTarget(target);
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

        return await messages.Take(count).ToListAsync(cancellationToken);
    }

    public Task<Message?> FindByIdAsync(long messageId, CancellationToken cancellationToken) =>
        db.Messages.AsNoTracking()
            .Include(message => message.Sender)
            .Include(message => message.Attachment)
            .SingleOrDefaultAsync(message => message.Id == messageId, cancellationToken);

    public Task<FileAttachment?> FindAttachmentByIdAsync(
        long attachmentId, CancellationToken cancellationToken) =>
        db.FileAttachments.AsNoTracking()
            .Include(attachment => attachment.Message)
            .SingleOrDefaultAsync(attachment => attachment.Id == attachmentId, cancellationToken);

    public Task<int> UpdateContentAsync(
        long messageId, string content, DateTimeOffset editedAt, CancellationToken cancellationToken) =>
        db.Messages
            .Where(message => message.Id == messageId && message.DeletedAt == null)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(message => message.Content, content)
                    .SetProperty(message => message.EditedAt, editedAt),
                cancellationToken);

    public Task<int> SoftDeleteAsync(
        long messageId, DateTimeOffset deletedAt, CancellationToken cancellationToken) =>
        db.Messages
            .Where(message => message.Id == messageId && message.DeletedAt == null)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(message => message.Content, (string?)null)
                    .SetProperty(message => message.DeletedAt, deletedAt),
                cancellationToken);

    public async Task<IReadOnlyList<long>> ListRecipientIdsAsync(
        MessageTarget target, CancellationToken cancellationToken)
    {
        if (target.ConversationId is { } conversationId)
        {
            var conversation = await db.PrivateConversations.AsNoTracking()
                .Where(conversation => conversation.Id == conversationId)
                .Select(conversation => new { conversation.User1Id, conversation.User2Id })
                .SingleOrDefaultAsync(cancellationToken);
            return conversation is null
                ? []
                : [conversation.User1Id, conversation.User2Id];
        }

        return await db.ChannelMembers.AsNoTracking()
            .Where(member => member.ChannelId == target.ChannelId)
            .Select(member => member.UserId)
            .ToListAsync(cancellationToken);
    }

    private IQueryable<Message> QueryTarget(MessageTarget target)
    {
        var query = db.Messages.AsNoTracking()
            .Include(message => message.Sender)
            .Include(message => message.Attachment);
        return target.ConversationId is { } conversationId
            ? query.Where(message => message.PrivateConversationId == conversationId)
            : query.Where(message => message.ChannelId == target.ChannelId);
    }

    private async Task<Message?> FindByClientMessageIdAsync(
        long senderId, Guid clientMessageId, CancellationToken cancellationToken) =>
        await db.Messages.AsNoTracking()
            .Include(message => message.Sender)
            .Include(message => message.Attachment)
            .SingleOrDefaultAsync(
                message => message.SenderId == senderId && message.ClientMessageId == clientMessageId,
                cancellationToken);

    private async Task LockTargetAsync(MessageTarget target, CancellationToken cancellationToken)
    {
        if (target.ConversationId is { } conversationId)
        {
            await db.PrivateConversations
                .FromSqlInterpolated(
                    $"SELECT * FROM private_conversations WHERE \"Id\" = {conversationId} FOR UPDATE")
                .AsNoTracking()
                .SingleOrDefaultAsync(cancellationToken);
            return;
        }

        var channelId = target.ChannelId!.Value;
        await db.Channels
            .FromSqlInterpolated($"SELECT * FROM channels WHERE \"Id\" = {channelId} FOR UPDATE")
            .AsNoTracking()
            .SingleOrDefaultAsync(cancellationToken);
    }

    private static void EnsureAccess(MessageTargetAccess access, MessageTarget target)
    {
        if (access == MessageTargetAccess.NotFound)
        {
            throw TargetNotFound(target);
        }

        if (access == MessageTargetAccess.Forbidden)
        {
            throw Forbidden(target);
        }
    }

    private static MessageForbiddenException Forbidden(MessageTarget target) =>
        target.ChannelId is not null
            ? new MessageForbiddenException(
                MessageConstants.Messages.NotAMember,
                MessageConstants.ErrorCodes.NotAMember)
            : new MessageForbiddenException(MessageConstants.Messages.NotAParticipant);

    private static void EnsureSameTarget(Message message, MessageTarget target)
    {
        if (!target.Matches(message))
        {
            throw new ClientMessageIdConflictException(
                MessageConstants.Messages.ClientMessageIdConflict);
        }
    }

    private static MessageException TargetNotFound(MessageTarget target) =>
        new MessageNotFoundException(target.ConversationId is not null
            ? MessageConstants.Messages.ConversationNotFound
            : MessageConstants.Messages.ChannelNotFound);

    private static bool IsClientMessageIdConflict(DbUpdateException exception) =>
        exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: MessageConstants.ClientMessageIdIndex
        };
}
