using LinkSpace.Api.Conversations;

namespace LinkSpace.Api.Tests.Conversations;

/// <summary>User search used to start a direct conversation (FR-2.1).</summary>
public sealed class UserSearchServiceTests
{
    private const long CurrentUser = 1;

    private readonly FakeConversationRepository _repository = new();
    private readonly ConversationService _service;

    public UserSearchServiceTests()
    {
        _service = new ConversationService(_repository);
    }

    [Fact]
    public async Task Search_TrimsQueryAndSearchesForCurrentUser()
    {
        await _service.SearchUsersAsync(CurrentUser, "  bob  ", afterUserId: null, pageSize: 50, CancellationToken.None);

        Assert.Equal("bob", _repository.SearchedQuery);
        Assert.Equal(CurrentUser, _repository.SearchedForUserId);
    }

    [Fact]
    public async Task Search_ReturnsEmptyPageWhenNobodyMatches()
    {
        var page = await _service.SearchUsersAsync(CurrentUser, "nobody", afterUserId: null, pageSize: 50, CancellationToken.None);

        Assert.Empty(page.Items);
        Assert.Null(page.NextCursor);
    }

    [Fact]
    public async Task Search_ReturnsNextCursorOnlyWhileMoreUsersExist()
    {
        _repository.SearchResults.Add(new PublicUserResponse(2, "Bob"));
        _repository.SearchResults.Add(new PublicUserResponse(3, "Bobas"));
        _repository.SearchResults.Add(new PublicUserResponse(4, "Bobutė"));

        var firstPage = await _service.SearchUsersAsync(CurrentUser, "bob", afterUserId: null, pageSize: 2, CancellationToken.None);
        var secondPage = await _service.SearchUsersAsync(CurrentUser, "bob", afterUserId: 3, pageSize: 2, CancellationToken.None);

        Assert.Equal(new[] { 2L, 3L }, firstPage.Items.Select(user => user.Id));
        Assert.Equal("3", firstPage.NextCursor);
        Assert.Equal(new[] { 4L }, secondPage.Items.Select(user => user.Id));
        Assert.Null(secondPage.NextCursor);
    }
}
