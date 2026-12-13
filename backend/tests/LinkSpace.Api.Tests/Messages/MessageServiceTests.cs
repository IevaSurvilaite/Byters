using LinkSpace.Api.Messaging;

namespace LinkSpace.Api.Tests.Messages;

public sealed class MessageServiceTests
{
    private const long Alice = 10;
    private const long Bob = 20;
    private const long Charlie = 30;
    private static readonly MessageTarget Direct = MessageTarget.Direct(100);
    private static readonly MessageTarget Channel = MessageTarget.Channel(200);

    private readonly FakeMessageRepository _repository = new();
    private readonly MessageService _service;

    public MessageServiceTests()
    {
        _repository.AddUser(Alice, "Alice");
        _repository.AddUser(Bob, "Bob");
        _repository.AddUser(Charlie, "Charlie");
        _repository.AddConversation(100, Alice, Bob);
        _repository.AddChannel(200, Alice, Bob);
        _service = new MessageService(_repository);
    }

    [Fact]
    public async Task Send_IsIdempotentAndAssignsSequenceNumbers()
    {
        var clientMessageId = Guid.NewGuid();

        var first = await _service.SendAsync(
            Alice, Direct, clientMessageId, "hello", CancellationToken.None);
        var retry = await _service.SendAsync(
            Alice, Direct, clientMessageId, "hello", CancellationToken.None);
        var next = await _service.SendAsync(
            Bob, Direct, Guid.NewGuid(), "reply", CancellationToken.None);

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
                Alice, Direct, Guid.NewGuid(), $"message {index}", CancellationToken.None);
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
            _service.SendAsync(Charlie, Channel, Guid.NewGuid(), "not a member", CancellationToken.None));

        Assert.Equal(MessageConstants.Messages.NotAParticipant, listException.Message);
        Assert.Equal(MessageConstants.Messages.NotAMember, sendException.Message);
        Assert.Empty(_repository.Messages);
    }

    [Fact]
    public async Task Send_RejectsReusingClientMessageIdInAnotherTarget()
    {
        var clientMessageId = Guid.NewGuid();
        await _service.SendAsync(
            Alice, Direct, clientMessageId, "direct", CancellationToken.None);

        var exception = await Assert.ThrowsAsync<ClientMessageIdConflictException>(() =>
            _service.SendAsync(Alice, Channel, clientMessageId, "channel", CancellationToken.None));

        Assert.Equal(MessageConstants.Messages.ClientMessageIdConflict, exception.Message);
        Assert.Single(_repository.Messages);
    }

    [Fact]
    public async Task EditAndDelete_EnforceAuthorAndPreserveDeletedMessagePosition()
    {
        var sent = await _service.SendAsync(
            Alice, Direct, Guid.NewGuid(), "original", CancellationToken.None);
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
            _service.SendAsync(Alice, Direct, Guid.NewGuid(), "  \n", CancellationToken.None));
        var tooLong = await Assert.ThrowsAsync<MessageValidationException>(() =>
            _service.SendAsync(
                Alice, Direct, Guid.NewGuid(), new string('x', 4001), CancellationToken.None));

        Assert.Equal(MessageConstants.Fields.Content, blank.Field);
        Assert.Equal(MessageConstants.Fields.Content, tooLong.Field);
        Assert.Empty(_repository.Messages);
    }
}
