using LinkSpace.Api.Conversations;
using LinkSpace.Api.Data.Entities;

namespace LinkSpace.Api.Tests.Conversations;

/// <summary>Business rules of the conversation list (FR-2.4).</summary>
public sealed class ConversationListServiceTests
{
    private const long CurrentUser = 1;
    private static readonly DateTimeOffset Now = new(2026, 12, 13, 12, 0, 0, TimeSpan.Zero);

    private readonly FakeConversationRepository _repository = new();
    private readonly ConversationService _service;

    public ConversationListServiceTests()
    {
        _service = new ConversationService(_repository);
    }

    [Fact]
    public async Task List_ReturnsEmptyPageWhenUserHasNoConversations()
    {
        var page = await _service.ListConversationsAsync(CurrentUser, offset: 0, pageSize: 50, CancellationToken.None);

        Assert.Empty(page.Items);
        Assert.Null(page.NextCursor);
    }

    [Fact]
    public async Task List_CombinesDirectConversationsAndChannels()
    {
        _repository.DirectRows.Add(new DirectConversationRow(10, 2, "Bob", Now, LastMessageAt: null));
        _repository.ChannelRows.Add(new ChannelConversationRow(10, "Bendras", Now.AddMinutes(-1), LastMessageAt: null));

        var page = await _service.ListConversationsAsync(CurrentUser, offset: 0, pageSize: 50, CancellationToken.None);

        Assert.Equal(2, page.Items.Count);
        var direct = Assert.IsType<DirectConversationResponse>(page.Items[0]);
        Assert.Equal("Bob", direct.Participant.DisplayName);
        var channel = Assert.IsType<ChannelConversationResponse>(page.Items[1]);
        Assert.Equal("Bendras", channel.Title);
    }

    [Fact]
    public async Task List_PutsNewestMessageFirstAndConversationsWithoutMessagesLast()
    {
        _repository.DirectRows.Add(new DirectConversationRow(1, 2, "OlderMessage", Now.AddDays(-3), Now.AddMinutes(-10)));
        _repository.DirectRows.Add(new DirectConversationRow(2, 3, "EmptyOld", Now.AddDays(-2), LastMessageAt: null));
        _repository.ChannelRows.Add(new ChannelConversationRow(1, "NewestMessage", Now.AddDays(-5), Now.AddMinutes(-1)));
        _repository.ChannelRows.Add(new ChannelConversationRow(2, "EmptyNew", Now.AddDays(-1), LastMessageAt: null));

        var page = await _service.ListConversationsAsync(CurrentUser, offset: 0, pageSize: 50, CancellationToken.None);

        Assert.Equal(new[] { "NewestMessage", "OlderMessage", "EmptyNew", "EmptyOld" }, page.Items.Select(TitleOf));
    }

    [Fact]
    public async Task List_ReturnsNextCursorOnlyWhileMoreItemsExist()
    {
        _repository.DirectRows.Add(new DirectConversationRow(1, 2, "A", Now.AddMinutes(-1), LastMessageAt: null));
        _repository.DirectRows.Add(new DirectConversationRow(2, 3, "B", Now.AddMinutes(-2), LastMessageAt: null));
        _repository.DirectRows.Add(new DirectConversationRow(3, 4, "C", Now.AddMinutes(-3), LastMessageAt: null));

        var firstPage = await _service.ListConversationsAsync(CurrentUser, offset: 0, pageSize: 2, CancellationToken.None);
        var secondPage = await _service.ListConversationsAsync(CurrentUser, offset: 2, pageSize: 2, CancellationToken.None);

        Assert.Equal(new[] { "A", "B" }, firstPage.Items.Select(TitleOf));
        Assert.Equal("2", firstPage.NextCursor);
        Assert.Equal(new[] { "C" }, secondPage.Items.Select(TitleOf));
        Assert.Null(secondPage.NextCursor);
    }

    [Fact]
    public async Task List_IncludesLastMessageWithSender()
    {
        _repository.AddUser(2, "Bob");
        _repository.Messages[5] = NewMessage(5, sender: 2, sequence: 3, content: "Labas");
        _repository.DirectRows.Add(new DirectConversationRow(10, 2, "Bob", Now.AddDays(-1), Now, LastMessageId: 5));
        _repository.ChannelRows.Add(new ChannelConversationRow(1, "Bendras", Now.AddDays(-2), LastMessageAt: null));

        var page = await _service.ListConversationsAsync(CurrentUser, offset: 0, pageSize: 50, CancellationToken.None);

        var direct = Assert.IsType<DirectConversationResponse>(page.Items[0]);
        Assert.NotNull(direct.LastMessage);
        Assert.Equal("Labas", direct.LastMessage.Content);
        Assert.Equal("Bob", direct.LastMessage.Sender.DisplayName);
        Assert.Equal(3, direct.LastMessage.SequenceNumber);
        var channel = Assert.IsType<ChannelConversationResponse>(page.Items[1]);
        Assert.Null(channel.LastMessage);
    }

    [Fact]
    public async Task List_ShowsDeletedLastMessageWithoutText()
    {
        _repository.AddUser(2, "Bob");
        var deleted = NewMessage(7, sender: 2, sequence: 1, content: null);
        deleted.DeletedAt = Now;
        _repository.Messages[7] = deleted;
        _repository.ChannelRows.Add(new ChannelConversationRow(1, "Bendras", Now.AddDays(-1), Now, LastMessageId: 7));

        var page = await _service.ListConversationsAsync(CurrentUser, offset: 0, pageSize: 50, CancellationToken.None);

        var channel = Assert.IsType<ChannelConversationResponse>(Assert.Single(page.Items));
        Assert.NotNull(channel.LastMessage);
        Assert.True(channel.LastMessage.IsDeleted);
        Assert.Null(channel.LastMessage.Content);
    }

    private Message NewMessage(long id, long sender, long sequence, string? content) =>
        new()
        {
            Id = id,
            SenderId = sender,
            Sender = _repository.Users[sender],
            ClientMessageId = Guid.NewGuid(),
            SequenceNo = sequence,
            Content = content,
            CreatedAt = Now
        };

    private static string TitleOf(object item) => item switch
    {
        DirectConversationResponse direct => direct.Participant.DisplayName,
        ChannelConversationResponse channel => channel.Title,
        _ => throw new InvalidOperationException()
    };
}
