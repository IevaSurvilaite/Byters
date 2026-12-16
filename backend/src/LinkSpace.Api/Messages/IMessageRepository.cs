using LinkSpace.Api.Data.Entities;

namespace LinkSpace.Api.Messaging;

public interface IMessageRepository
{
    Task<MessageTargetAccess> CheckAccessAsync(
        MessageTarget target, long currentUserId, CancellationToken cancellationToken);

    Task<MessageWriteResult> AddAsync(
        long senderId,
        MessageTarget target,
        Guid clientMessageId,
        string? content,
        NewAttachmentMetadata? attachment,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<Message>> ListAsync(
        MessageTarget target,
        long? beforeSequence,
        long? afterSequence,
        int count,
        CancellationToken cancellationToken);

    Task<Message?> FindByIdAsync(long messageId, CancellationToken cancellationToken);

    Task<FileAttachment?> FindAttachmentByIdAsync(long attachmentId, CancellationToken cancellationToken);

    Task<int> UpdateContentAsync(
        long messageId, string content, DateTimeOffset editedAt, CancellationToken cancellationToken);

    Task<int> SoftDeleteAsync(
        long messageId, DateTimeOffset deletedAt, CancellationToken cancellationToken);

    Task<IReadOnlyList<long>> ListRecipientIdsAsync(
        MessageTarget target, CancellationToken cancellationToken);
}
