using LinkSpace.Api.Conversations;

namespace LinkSpace.Api.Tests.Conversations;

/// <summary>Business rules of private conversations (FR-2.1 - FR-2.3, BR-4).</summary>
public sealed class ConversationServiceTests
{
    private const long Alice = 7;
    private const long Bob = 3;

    private readonly FakeConversationRepository _repository = new();
    private readonly ConversationService _service;

    public ConversationServiceTests()
    {
        _repository.AddUser(Alice, "Alice");
        _repository.AddUser(Bob, "Bob");
        _service = new ConversationService(_repository);
    }

    [Fact]
    public async Task CreateOrGet_RejectsConversationWithSelf()
    {
        var exception = await Assert.ThrowsAsync<ConversationValidationException>(() =>
            _service.CreateOrGetDirectConversationAsync(Alice, Alice, CancellationToken.None));

        Assert.Equal(ConversationConstants.JsonFields.UserId, exception.Field);
        Assert.Equal(0, _repository.AddCalls);
    }

    [Fact]
    public async Task CreateOrGet_RejectsUnknownUser()
    {
        await Assert.ThrowsAsync<ConversationUserNotFoundException>(() =>
            _service.CreateOrGetDirectConversationAsync(Alice, 999, CancellationToken.None));

        Assert.Equal(0, _repository.AddCalls);
    }

    [Fact]
    public async Task CreateOrGet_CreatesConversationWithSmallerUserIdFirst()
    {
        var result = await _service.CreateOrGetDirectConversationAsync(Alice, Bob, CancellationToken.None);

        Assert.True(result.WasCreated);
        var stored = Assert.Single(_repository.Conversations);
        Assert.Equal(Bob, stored.User1Id);
        Assert.Equal(Alice, stored.User2Id);
        Assert.Equal(Bob, result.Conversation.Participant.Id);
        Assert.Equal("Bob", result.Conversation.Participant.DisplayName);
    }

    [Fact]
    public async Task CreateOrGet_ReturnsSameConversationWhenOtherUserStartsIt()
    {
        var first = await _service.CreateOrGetDirectConversationAsync(Alice, Bob, CancellationToken.None);
        var second = await _service.CreateOrGetDirectConversationAsync(Bob, Alice, CancellationToken.None);

        Assert.False(second.WasCreated);
        Assert.Equal(first.Conversation.Id, second.Conversation.Id);
        Assert.Equal(Alice, second.Conversation.Participant.Id);
        Assert.Single(_repository.Conversations);
    }

    [Fact]
    public async Task CreateOrGet_ReturnsExistingConversationWhenParallelRequestCreatedIt()
    {
        _repository.SimulateParallelCreate = true;

        var result = await _service.CreateOrGetDirectConversationAsync(Alice, Bob, CancellationToken.None);

        Assert.False(result.WasCreated);
        Assert.Equal(_repository.Conversations.Single().Id, result.Conversation.Id);
    }
}
