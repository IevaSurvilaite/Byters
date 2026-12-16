namespace LinkSpace.Api.Messaging;

public interface IMessageService
{
    Task<MessageMutationResult> SendAsync(
        long senderId,
        MessageTarget target,
        Guid clientMessageId,
        string? content,
        IFormFile? attachment,
        CancellationToken cancellationToken);

    Task EnsureCanSendAsync(long currentUserId, MessageTarget target, CancellationToken cancellationToken);

    Task<MessagePageResponse> ListAsync(
        long currentUserId,
        MessageTarget target,
        long? beforeSequence,
        long? afterSequence,
        int pageSize,
        CancellationToken cancellationToken);

    Task<MessageMutationResult> EditAsync(
        long currentUserId, long messageId, string? content, CancellationToken cancellationToken);

    Task<MessageMutationResult> DeleteAsync(
        long currentUserId, long messageId, CancellationToken cancellationToken);

    Task<AttachmentDownload> DownloadAttachmentAsync(
        long currentUserId, long attachmentId, CancellationToken cancellationToken);
}
