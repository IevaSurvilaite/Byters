using System.Text;
using LinkSpace.Api.Conversations;
using LinkSpace.Api.Messaging;
using Microsoft.AspNetCore.Http;

namespace LinkSpace.Api.Tests.Messages;

internal sealed class FakeMessageService : IMessageService
{
    public MessageMutationResult SendResult { get; set; } =
        new(SampleMessage(), [MessageModuleApiFactory.CurrentUserId, 17], WasChanged: true);

    public MessageMutationResult EditResult { get; set; } =
        new(SampleMessage(edited: true), [MessageModuleApiFactory.CurrentUserId, 17], WasChanged: true);

    public MessageMutationResult DeleteResult { get; set; } =
        new(SampleMessage(deleted: true), [MessageModuleApiFactory.CurrentUserId, 17], WasChanged: true);

    public MessagePageResponse ListResult { get; set; } = new([], false, null, false, null);
    public long RequestedUserId { get; private set; }
    public MessageTarget RequestedTarget { get; private set; }
    public string? RequestedContent { get; private set; }
    public int SendCalls { get; private set; }
    public bool ReceivedAttachment { get; private set; }
    public MessageException? SendException { get; set; }

    public void Reset()
    {
        SendResult = new MessageMutationResult(
            SampleMessage(), [MessageModuleApiFactory.CurrentUserId, 17], WasChanged: true);
        EditResult = new MessageMutationResult(
            SampleMessage(edited: true), [MessageModuleApiFactory.CurrentUserId, 17], WasChanged: true);
        DeleteResult = new MessageMutationResult(
            SampleMessage(deleted: true), [MessageModuleApiFactory.CurrentUserId, 17], WasChanged: true);
        ListResult = new MessagePageResponse([], false, null, false, null);
        RequestedUserId = 0;
        RequestedTarget = default;
        RequestedContent = null;
        SendCalls = 0;
        ReceivedAttachment = false;
        SendException = null;
    }

    public Task<MessageMutationResult> SendAsync(
        long senderId,
        MessageTarget target,
        Guid clientMessageId,
        string? content,
        IFormFile? attachment,
        CancellationToken cancellationToken)
    {
        if (SendException is not null)
        {
            throw SendException;
        }

        RequestedUserId = senderId;
        RequestedTarget = target;
        RequestedContent = content;
        ReceivedAttachment = attachment is not null;
        SendCalls++;
        return Task.FromResult(SendResult);
    }

    public Task EnsureCanSendAsync(
        long currentUserId, MessageTarget target, CancellationToken cancellationToken)
    {
        RequestedUserId = currentUserId;
        RequestedTarget = target;
        return Task.CompletedTask;
    }

    public Task<MessagePageResponse> ListAsync(
        long currentUserId,
        MessageTarget target,
        long? beforeSequence,
        long? afterSequence,
        int pageSize,
        CancellationToken cancellationToken)
    {
        RequestedUserId = currentUserId;
        RequestedTarget = target;
        return Task.FromResult(ListResult);
    }

    public Task<MessageMutationResult> EditAsync(
        long currentUserId, long messageId, string? content, CancellationToken cancellationToken)
    {
        RequestedUserId = currentUserId;
        RequestedContent = content;
        return Task.FromResult(EditResult);
    }

    public Task<MessageMutationResult> DeleteAsync(
        long currentUserId, long messageId, CancellationToken cancellationToken)
    {
        RequestedUserId = currentUserId;
        return Task.FromResult(DeleteResult);
    }

    public Task<AttachmentDownload> DownloadAttachmentAsync(
        long currentUserId, long attachmentId, CancellationToken cancellationToken) =>
        Task.FromResult(new AttachmentDownload(
            new MemoryStream(Encoding.UTF8.GetBytes("test file")),
            "test.txt",
            "text/plain"));

    public static MessageResponse SampleMessage(
        bool edited = false, bool deleted = false) =>
        new(
            15,
            new PublicUserResponse(MessageModuleApiFactory.CurrentUserId, "Alice"),
            10,
            null,
            Guid.Parse("30e41ae4-2e5e-46ae-a558-76f761889df6"),
            3,
            deleted ? null : "hello",
            edited,
            deleted,
            DateTimeOffset.Parse("2026-12-13T10:00:00Z"),
            edited ? DateTimeOffset.Parse("2026-12-13T10:01:00Z") : null,
            deleted ? DateTimeOffset.Parse("2026-12-13T10:02:00Z") : null);
}

internal sealed class RecordingMessageEventPublisher : IMessageEventPublisher
{
    public List<(string Name, MessageResponse Message, IReadOnlyList<long> Recipients)> Events { get; } = [];

    public Task MessageCreatedAsync(
        MessageResponse message, IReadOnlyList<long> recipientIds, CancellationToken cancellationToken)
    {
        Events.Add((MessageConstants.Events.Created, message, recipientIds));
        return Task.CompletedTask;
    }

    public Task MessageUpdatedAsync(
        MessageResponse message, IReadOnlyList<long> recipientIds, CancellationToken cancellationToken)
    {
        Events.Add((MessageConstants.Events.Updated, message, recipientIds));
        return Task.CompletedTask;
    }

    public Task MessageDeletedAsync(
        MessageResponse message, IReadOnlyList<long> recipientIds, CancellationToken cancellationToken)
    {
        Events.Add((MessageConstants.Events.Deleted, message, recipientIds));
        return Task.CompletedTask;
    }
}
