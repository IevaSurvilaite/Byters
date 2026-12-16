using LinkSpace.Api.Data.Entities;
using Microsoft.Extensions.Logging;

namespace LinkSpace.Api.Messaging;

public sealed class MessageService(
    IMessageRepository repository,
    IAttachmentStorage attachmentStorage,
    ILogger<MessageService> logger) : IMessageService
{
    public async Task<MessageMutationResult> SendAsync(
        long senderId,
        MessageTarget target,
        Guid clientMessageId,
        string? content,
        IFormFile? attachment,
        CancellationToken cancellationToken)
    {
        if (clientMessageId == Guid.Empty)
        {
            throw new MessageValidationException(
                MessageConstants.Fields.ClientMessageId,
                MessageConstants.Messages.InvalidClientMessageId);
        }

        await EnsureAccessAsync(target, senderId, cancellationToken);
        var normalizedContent = ValidateContent(content, attachment is not null);
        ValidatedAttachment? validatedAttachment = null;
        if (attachment is not null)
        {
            validatedAttachment = await AttachmentFileValidator.ValidateAsync(attachment, cancellationToken);
        }

        string? storageKey = null;
        if (attachment is not null)
        {
            storageKey = await attachmentStorage.SaveAsync(attachment, cancellationToken);
        }

        MessageWriteResult result;
        try
        {
            var metadata = validatedAttachment is null || storageKey is null
                ? null
                : new NewAttachmentMetadata(
                    validatedAttachment.FileName,
                    validatedAttachment.SizeBytes,
                    validatedAttachment.ContentType,
                    storageKey);
            result = await repository.AddAsync(
                senderId, target, clientMessageId, normalizedContent, metadata, cancellationToken);
            if (!result.WasCreated && storageKey is not null)
            {
                await attachmentStorage.DeleteAsync(storageKey, CancellationToken.None);
            }
        }
        catch (Exception operationException) when (storageKey is not null)
        {
            try
            {
                await attachmentStorage.DeleteAsync(storageKey, CancellationToken.None);
            }
            catch (Exception cleanupException)
            {
                logger.LogError(
                    cleanupException,
                    "Failed to clean up an attachment after its message could not be saved.");
                throw new AggregateException(
                    "The attachment upload failed and its temporary storage could not be cleaned up.",
                    operationException,
                    cleanupException);
            }

            throw;
        }

        var recipientIds = result.WasCreated
            ? await repository.ListRecipientIdsAsync(target, cancellationToken)
            : [];
        return new MessageMutationResult(
            MessageResponse.From(result.Message), recipientIds, result.WasCreated);
    }

    public Task EnsureCanSendAsync(
        long currentUserId, MessageTarget target, CancellationToken cancellationToken) =>
        EnsureAccessAsync(target, currentUserId, cancellationToken);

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

    public async Task<AttachmentDownload> DownloadAttachmentAsync(
        long currentUserId, long attachmentId, CancellationToken cancellationToken)
    {
        var attachment = await repository.FindAttachmentByIdAsync(attachmentId, cancellationToken)
            ?? throw new MessageNotFoundException(MessageConstants.Messages.MessageNotFound);
        if (attachment.Message.DeletedAt is not null)
        {
            throw new MessageNotFoundException(MessageConstants.Messages.MessageNotFound);
        }

        await EnsureAccessAsync(TargetFrom(attachment.Message), currentUserId, cancellationToken);
        return new AttachmentDownload(
            attachmentStorage.OpenRead(attachment.StorageKey),
            attachment.FileName,
            attachment.ContentType);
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

    private static string? ValidateContent(string? content, bool hasAttachment = false)
    {
        if (content?.Length > MessageConstants.ContentMaxLength)
        {
            throw new MessageValidationException(
                MessageConstants.Fields.Content,
                MessageConstants.Messages.ContentTooLong);
        }

        if (string.IsNullOrWhiteSpace(content) && !hasAttachment)
        {
            throw new MessageValidationException(
                MessageConstants.Fields.Content,
                MessageConstants.Messages.InvalidContent);
        }

        return string.IsNullOrWhiteSpace(content) ? null : content;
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
