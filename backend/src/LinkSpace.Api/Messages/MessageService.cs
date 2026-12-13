using LinkSpace.Api.Data.Entities;

namespace LinkSpace.Api.Messaging;

public sealed class MessageService(IMessageRepository repository) : IMessageService
{
    public async Task<MessageMutationResult> SendAsync(
        long senderId,
        MessageTarget target,
        Guid clientMessageId,
        string content,
        CancellationToken cancellationToken)
    {
        ValidateContent(content);
        if (clientMessageId == Guid.Empty)
        {
            throw new MessageValidationException(
                MessageConstants.Fields.ClientMessageId,
                MessageConstants.Messages.InvalidClientMessageId);
        }

        await EnsureAccessAsync(target, senderId, cancellationToken);
        var result = await repository.AddAsync(
            senderId, target, clientMessageId, content, cancellationToken);
        var recipientIds = result.WasCreated
            ? await repository.ListRecipientIdsAsync(target, cancellationToken)
            : [];
        return new MessageMutationResult(
            MessageResponse.From(result.Message), recipientIds, result.WasCreated);
    }

    public async Task<MessagePageResponse> ListAsync(
        long currentUserId,
        MessageTarget target,
        long? beforeSequence,
        long? afterSequence,
        int pageSize,
        CancellationToken cancellationToken)
    {
        if (beforeSequence is not null && afterSequence is not null)
        {
            throw new MessageValidationException(
                MessageConstants.Fields.BeforeSequence,
                MessageConstants.Messages.InvalidCursor);
        }

        if (beforeSequence is < 1)
        {
            throw new MessageValidationException(
                MessageConstants.Fields.BeforeSequence,
                MessageConstants.Messages.InvalidCursor);
        }

        if (afterSequence is < 0)
        {
            throw new MessageValidationException(
                MessageConstants.Fields.AfterSequence,
                MessageConstants.Messages.InvalidCursor);
        }

        if (pageSize is < MessageConstants.PageSizeMin or > MessageConstants.PageSizeMax)
        {
            throw new MessageValidationException(
                MessageConstants.Fields.Limit,
                MessageConstants.Messages.InvalidLimit);
        }

        await EnsureAccessAsync(target, currentUserId, cancellationToken);
        var messages = (await repository.ListAsync(
            target, beforeSequence, afterSequence, pageSize + 1, cancellationToken)).ToList();
        var hasMore = messages.Count > pageSize;
        if (hasMore)
        {
            messages.RemoveAt(pageSize);
        }

        var hasOlder = false;
        var hasNewer = false;
        long? nextBeforeSequence = null;
        long? nextAfterSequence = null;

        if (afterSequence is not null)
        {
            hasNewer = hasMore;
            if (hasNewer)
            {
                nextAfterSequence = messages[^1].SequenceNo;
            }
        }
        else
        {
            hasOlder = hasMore;
            if (hasOlder)
            {
                nextBeforeSequence = messages[^1].SequenceNo;
            }

            messages.Reverse();
        }

        return new MessagePageResponse(
            messages.Select(MessageResponse.From).ToList(),
            hasOlder,
            nextBeforeSequence,
            hasNewer,
            nextAfterSequence);
    }

    public async Task<MessageMutationResult> EditAsync(
        long currentUserId, long messageId, string? content, CancellationToken cancellationToken)
    {
        ValidateContent(content);
        var message = await FindAccessibleMessageAsync(messageId, currentUserId, cancellationToken);
        EnsureAuthor(message, currentUserId);
        if (message.DeletedAt is not null)
        {
            throw new MessageDeletedException(MessageConstants.Messages.MessageDeleted);
        }

        var affected = await repository.UpdateContentAsync(
            messageId, content!, DateTimeOffset.UtcNow, cancellationToken);
        message = await repository.FindByIdAsync(messageId, cancellationToken)
            ?? throw new MessageNotFoundException(MessageConstants.Messages.MessageNotFound);
        if (affected == 0 && message.DeletedAt is not null)
        {
            throw new MessageDeletedException(MessageConstants.Messages.MessageDeleted);
        }

        if (affected == 0)
        {
            throw new InvalidOperationException();
        }

        var target = TargetFrom(message);
        var recipientIds = await repository.ListRecipientIdsAsync(target, cancellationToken);
        return new MessageMutationResult(MessageResponse.From(message), recipientIds, WasChanged: true);
    }

    public async Task<MessageMutationResult> DeleteAsync(
        long currentUserId, long messageId, CancellationToken cancellationToken)
    {
        var message = await FindAccessibleMessageAsync(messageId, currentUserId, cancellationToken);
        EnsureAuthor(message, currentUserId);
        if (message.DeletedAt is not null)
        {
            return new MessageMutationResult(MessageResponse.From(message), [], WasChanged: false);
        }

        var affected = await repository.SoftDeleteAsync(
            messageId, DateTimeOffset.UtcNow, cancellationToken);
        message = await repository.FindByIdAsync(messageId, cancellationToken)
            ?? throw new MessageNotFoundException(MessageConstants.Messages.MessageNotFound);
        if (affected == 0 && message.DeletedAt is null)
        {
            throw new InvalidOperationException();
        }

        if (affected == 0)
        {
            return new MessageMutationResult(MessageResponse.From(message), [], WasChanged: false);
        }

        var target = TargetFrom(message);
        var recipientIds = await repository.ListRecipientIdsAsync(target, cancellationToken);
        return new MessageMutationResult(MessageResponse.From(message), recipientIds, WasChanged: true);
    }

    private async Task<Message> FindAccessibleMessageAsync(
        long messageId, long currentUserId, CancellationToken cancellationToken)
    {
        var message = await repository.FindByIdAsync(messageId, cancellationToken)
            ?? throw new MessageNotFoundException(MessageConstants.Messages.MessageNotFound);
        await EnsureAccessAsync(TargetFrom(message), currentUserId, cancellationToken);
        return message;
    }

    private async Task EnsureAccessAsync(
        MessageTarget target, long currentUserId, CancellationToken cancellationToken)
    {
        var access = await repository.CheckAccessAsync(target, currentUserId, cancellationToken);
        if (access == MessageTargetAccess.NotFound)
        {
            throw new MessageNotFoundException(target.ConversationId is not null
                ? MessageConstants.Messages.ConversationNotFound
                : MessageConstants.Messages.ChannelNotFound);
        }

        if (access == MessageTargetAccess.Forbidden)
        {
            throw target.ChannelId is not null
                ? new MessageForbiddenException(
                    MessageConstants.Messages.NotAMember,
                    MessageConstants.ErrorCodes.NotAMember)
                : new MessageForbiddenException(MessageConstants.Messages.NotAParticipant);
        }
    }

    private static void ValidateContent(string? content)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            throw new MessageValidationException(
                MessageConstants.Fields.Content,
                MessageConstants.Messages.InvalidContent);
        }

        if (content.Length > MessageConstants.ContentMaxLength)
        {
            throw new MessageValidationException(
                MessageConstants.Fields.Content,
                MessageConstants.Messages.ContentTooLong);
        }
    }

    private static void EnsureAuthor(Message message, long currentUserId)
    {
        if (message.SenderId != currentUserId)
        {
            throw new MessageForbiddenException(MessageConstants.Messages.NotAuthor);
        }
    }

    private static MessageTarget TargetFrom(Message message) =>
        message.PrivateConversationId is { } conversationId
            ? MessageTarget.Direct(conversationId)
            : MessageTarget.Channel(message.ChannelId!.Value);
}
