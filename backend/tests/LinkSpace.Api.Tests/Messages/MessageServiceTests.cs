using LinkSpace.Api.Data.Entities;
using LinkSpace.Api.Messaging;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace LinkSpace.Api.Tests.Messages;

public sealed class MessageServiceTests
{
    private const long Alice = 10;
    private const long Bob = 20;
    private const long Charlie = 30;
    private static readonly MessageTarget Direct = MessageTarget.Direct(100);
    private static readonly MessageTarget Channel = MessageTarget.Channel(200);

    private readonly FakeMessageRepository _repository = new();
    private readonly InMemoryAttachmentStorage _attachmentStorage = new();
    private readonly MessageService _service;

    public MessageServiceTests()
    {
        _repository.AddUser(Alice, "Alice");
        _repository.AddUser(Bob, "Bob");
        _repository.AddUser(Charlie, "Charlie");
        _repository.AddConversation(100, Alice, Bob);
        _repository.AddChannel(200, Alice, Bob);
        _service = new MessageService(
            _repository, _attachmentStorage, NullLogger<MessageService>.Instance);
    }

    [Fact]
    public async Task Send_IsIdempotentAndAssignsSequenceNumbers()
    {
        var clientMessageId = Guid.NewGuid();

        var first = await _service.SendAsync(
            Alice, Direct, clientMessageId, "hello", null, CancellationToken.None);
        var retry = await _service.SendAsync(
            Alice, Direct, clientMessageId, "hello", null, CancellationToken.None);
        var next = await _service.SendAsync(
            Bob, Direct, Guid.NewGuid(), "reply", null, CancellationToken.None);

        Assert.True(first.WasChanged);
        Assert.False(retry.WasChanged);
        Assert.Equal(first.Message.Id, retry.Message.Id);
        Assert.Equal(1, first.Message.SequenceNumber);
        Assert.Equal(2, next.Message.SequenceNumber);
        Assert.Equal([Alice, Bob], first.RecipientIds);
        Assert.Equal(2, _repository.Messages.Count);
    }

    [Fact]
    public async Task List_ReturnsLatestThirtyAscendingAndSupportsOlderAndCatchUpPages()
    {
        for (var index = 1; index <= 32; index++)
        {
            await _service.SendAsync(
                Alice, Direct, Guid.NewGuid(), $"message {index}", null, CancellationToken.None);
        }

        var latest = await _service.ListAsync(
            Alice, Direct, null, null, 30, CancellationToken.None);
        var older = await _service.ListAsync(
            Alice, Direct, latest.NextBeforeSequence, null, 30, CancellationToken.None);
        var catchUp = await _service.ListAsync(
            Alice, Direct, null, 1, 1, CancellationToken.None);

        Assert.Equal(Enumerable.Range(3, 30).Select(value => (long)value),
            latest.Items.Select(message => message.SequenceNumber));
        Assert.True(latest.HasOlder);
        Assert.Equal(3, latest.NextBeforeSequence);
        Assert.Equal([1L, 2L], older.Items.Select(message => message.SequenceNumber));
        Assert.False(older.HasOlder);
        Assert.Equal([2L], catchUp.Items.Select(message => message.SequenceNumber));
        Assert.True(catchUp.HasNewer);
        Assert.Equal(2, catchUp.NextAfterSequence);
    }

    [Fact]
    public async Task ListAndSend_RequireConversationOrChannelMembership()
    {
        var listException = await Assert.ThrowsAsync<MessageForbiddenException>(() =>
            _service.ListAsync(Charlie, Direct, null, null, 30, CancellationToken.None));
        var sendException = await Assert.ThrowsAsync<MessageForbiddenException>(() =>
            _service.SendAsync(
                Charlie, Channel, Guid.NewGuid(), "not a member", null, CancellationToken.None));

        Assert.Equal(MessageConstants.Messages.NotAParticipant, listException.Message);
        Assert.Equal(MessageConstants.Messages.NotAMember, sendException.Message);
        Assert.Empty(_repository.Messages);
    }

    [Fact]
    public async Task Send_RejectsReusingClientMessageIdInAnotherTarget()
    {
        var clientMessageId = Guid.NewGuid();
        await _service.SendAsync(
            Alice, Direct, clientMessageId, "direct", null, CancellationToken.None);

        var exception = await Assert.ThrowsAsync<ClientMessageIdConflictException>(() =>
            _service.SendAsync(Alice, Channel, clientMessageId, "channel", null, CancellationToken.None));

        Assert.Equal(MessageConstants.Messages.ClientMessageIdConflict, exception.Message);
        Assert.Single(_repository.Messages);
    }

    [Fact]
    public async Task EditAndDelete_EnforceAuthorAndPreserveDeletedMessagePosition()
    {
        var sent = await _service.SendAsync(
            Alice, Direct, Guid.NewGuid(), "original", null, CancellationToken.None);
        var notAuthor = await Assert.ThrowsAsync<MessageForbiddenException>(() =>
            _service.EditAsync(Bob, sent.Message.Id, "changed", CancellationToken.None));

        var edited = await _service.EditAsync(Alice, sent.Message.Id, "edited", CancellationToken.None);
        var deleted = await _service.DeleteAsync(Alice, sent.Message.Id, CancellationToken.None);
        var duplicateDelete = await _service.DeleteAsync(Alice, sent.Message.Id, CancellationToken.None);
        var editDeleted = await Assert.ThrowsAsync<MessageDeletedException>(() =>
            _service.EditAsync(Alice, sent.Message.Id, "too late", CancellationToken.None));

        Assert.Equal(MessageConstants.Messages.NotAuthor, notAuthor.Message);
        Assert.True(edited.Message.IsEdited);
        Assert.True(deleted.WasChanged);
        Assert.False(duplicateDelete.WasChanged);
        Assert.True(deleted.Message.IsDeleted);
        Assert.Null(deleted.Message.Content);
        Assert.Equal(sent.Message.SequenceNumber, deleted.Message.SequenceNumber);
        Assert.Equal(MessageConstants.Messages.MessageDeleted, editDeleted.Message);
    }

    [Fact]
    public async Task Send_RejectsWhitespaceAndOverlongContent()
    {
        var blank = await Assert.ThrowsAsync<MessageValidationException>(() =>
            _service.SendAsync(Alice, Direct, Guid.NewGuid(), "  \n", null, CancellationToken.None));
        var tooLong = await Assert.ThrowsAsync<MessageValidationException>(() =>
            _service.SendAsync(
                Alice, Direct, Guid.NewGuid(), new string('x', 4001), null, CancellationToken.None));

        Assert.Equal(MessageConstants.Fields.Content, blank.Field);
        Assert.Equal(MessageConstants.Fields.Content, tooLong.Field);
        Assert.Empty(_repository.Messages);
    }

    [Fact]
    public async Task SendAttachment_AllowsEmptyTextAndDownloadRequiresCurrentAccess()
    {
        var image = CreateUpload([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A], "photo.png");
        var sent = await _service.SendAsync(
            Alice, Direct, Guid.NewGuid(), "  ", image, CancellationToken.None);

        Assert.True(sent.WasChanged);
        Assert.Null(sent.Message.Content);
        Assert.Equal("photo.png", sent.Message.Attachment?.FileName);
        Assert.Equal(8, sent.Message.Attachment?.SizeBytes);
        Assert.Equal("image/png", sent.Message.Attachment?.ContentType);
        Assert.EndsWith("/download", sent.Message.Attachment!.DownloadUrl);

        var downloaded = await _service.DownloadAttachmentAsync(
            Bob, sent.Message.Attachment.Id, CancellationToken.None);
        Assert.Equal("photo.png", downloaded.FileName);
        Assert.Equal("image/png", downloaded.ContentType);

        await Assert.ThrowsAsync<MessageForbiddenException>(() =>
            _service.DownloadAttachmentAsync(Charlie, sent.Message.Attachment.Id, CancellationToken.None));

        await _service.DeleteAsync(Alice, sent.Message.Id, CancellationToken.None);
        await Assert.ThrowsAsync<MessageNotFoundException>(() =>
            _service.DownloadAttachmentAsync(Alice, sent.Message.Attachment.Id, CancellationToken.None));
    }

    [Fact]
    public async Task SendAttachment_RejectsExecutableContentAndOversizedFiles()
    {
        var executableDisguisedAsImage = CreateUpload([0x4D, 0x5A, 0x00, 0x00], "photo.png");
        var unsupported = await Assert.ThrowsAsync<UnsupportedAttachmentTypeException>(() =>
            _service.SendAsync(
                Alice, Direct, Guid.NewGuid(), null, executableDisguisedAsImage, CancellationToken.None));

        var oversized = new FormFile(
            new MemoryStream(new byte[checked((int)MessageConstants.MaxAttachmentSizeBytes + 1)]),
            0,
            MessageConstants.MaxAttachmentSizeBytes + 1,
            "file",
            "large.pdf");
        var tooLarge = await Assert.ThrowsAsync<AttachmentTooLargeException>(() =>
            _service.SendAsync(Alice, Direct, Guid.NewGuid(), null, oversized, CancellationToken.None));

        Assert.Equal(MessageConstants.Messages.UnsupportedAttachmentType, unsupported.Message);
        Assert.Equal(MessageConstants.Messages.AttachmentTooLarge, tooLarge.Message);
        Assert.Empty(_repository.Messages);
        Assert.Empty(_attachmentStorage.Keys);
    }

    [Fact]
    public async Task SendAttachment_RetryKeepsOriginalAndRemovesDuplicateUpload()
    {
        var clientMessageId = Guid.NewGuid();
        var firstUpload = CreateUpload([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A], "first.png");
        var first = await _service.SendAsync(
            Alice, Channel, clientMessageId, null, firstUpload, CancellationToken.None);
        var retryUpload = CreateUpload([0xFF, 0xD8, 0xFF], "retry.jpg");

        var retry = await _service.SendAsync(
            Alice, Channel, clientMessageId, null, retryUpload, CancellationToken.None);

        Assert.False(retry.WasChanged);
        Assert.Equal(first.Message.Id, retry.Message.Id);
        Assert.Equal("first.png", retry.Message.Attachment?.FileName);
        Assert.Single(_attachmentStorage.Keys);
    }

    [Fact]
    public async Task SendAttachment_AllowsAnEmptyFile()
    {
        var emptyFile = CreateUpload([], "empty.bin");

        var sent = await _service.SendAsync(
            Alice, Channel, Guid.NewGuid(), null, emptyFile, CancellationToken.None);

        Assert.True(sent.WasChanged);
        Assert.Equal(0, sent.Message.Attachment?.SizeBytes);
        Assert.Equal("application/octet-stream", sent.Message.Attachment?.ContentType);
    }

    [Fact]
    public async Task FileSystemAttachmentStorage_UsesRandomKeysAndDoesNotAllowPathTraversal()
    {
        var rootPath = Path.Combine(Path.GetTempPath(), $"byters-attachments-{Guid.NewGuid():N}");
        try
        {
            var environment = WebApplication.CreateBuilder().Environment;
            var storage = new FileSystemAttachmentStorage(
                Options.Create(new AttachmentStorageOptions { RootPath = rootPath }),
                environment);
            var file = CreateUpload([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A], "photo.png");

            var key = await storage.SaveAsync(file, CancellationToken.None);
            Assert.Matches("^[0-9a-f]{32}$", key);
            Assert.Throws<InvalidOperationException>(() => storage.OpenRead("../outside"));
            if (!OperatingSystem.IsWindows())
            {
                var mode = File.GetUnixFileMode(Path.Combine(rootPath, key));
                Assert.Equal(
                    UnixFileMode.UserRead | UnixFileMode.UserWrite,
                    mode & (UnixFileMode.UserRead | UnixFileMode.UserWrite |
                            UnixFileMode.GroupRead | UnixFileMode.GroupWrite |
                            UnixFileMode.OtherRead | UnixFileMode.OtherWrite));
            }

            using (var saved = storage.OpenRead(key))
            using (var contents = new MemoryStream())
            {
                await saved.CopyToAsync(contents);
                Assert.Equal([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A], contents.ToArray());
            }

            await storage.DeleteAsync(key, CancellationToken.None);
            Assert.Throws<FileNotFoundException>(() => storage.OpenRead(key));
        }
        finally
        {
            if (Directory.Exists(rootPath))
            {
                Directory.Delete(rootPath, recursive: true);
            }
        }
    }

    private static FormFile CreateUpload(byte[] bytes, string fileName)
    {
        var stream = new MemoryStream(bytes);
        return new FormFile(stream, 0, stream.Length, "file", fileName)
        {
            Headers = new HeaderDictionary(),
            ContentType = "application/octet-stream"
        };
    }
}

internal sealed class InMemoryAttachmentStorage : IAttachmentStorage
{
    private readonly Dictionary<string, byte[]> _files = [];

    public IReadOnlyCollection<string> Keys => _files.Keys;

    public async Task<string> SaveAsync(IFormFile file, CancellationToken cancellationToken)
    {
        await using var source = file.OpenReadStream();
        using var buffer = new MemoryStream();
        await source.CopyToAsync(buffer, cancellationToken);
        var key = Guid.NewGuid().ToString("N");
        _files.Add(key, buffer.ToArray());
        return key;
    }

    public Task DeleteAsync(string storageKey, CancellationToken cancellationToken)
    {
        _files.Remove(storageKey);
        return Task.CompletedTask;
    }

    public Stream OpenRead(string storageKey) => new MemoryStream(_files[storageKey], writable: false);
}
