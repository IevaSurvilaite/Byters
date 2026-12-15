using LinkSpace.Api.Conversations;

namespace LinkSpace.Api.Tests.Conversations;

/// <summary>Service stub for endpoint tests: returns a prepared result or throws a prepared exception.</summary>
public sealed class FakeConversationService : IConversationService
{
    public DirectConversationResult? Result { get; set; }
    public Exception? ExceptionToThrow { get; set; }
    public int Calls { get; private set; }
    public long? RequestedCurrentUserId { get; private set; }
    public long? RequestedOtherUserId { get; private set; }
    public ConversationPageResponse PageResult { get; set; } = new([], null);
    public UserPageResponse UserPageResult { get; set; } = new([], null);
    public string? RequestedQuery { get; private set; }
    public long? RequestedAfterUserId { get; private set; }
    public int? RequestedOffset { get; private set; }
    public int? RequestedPageSize { get; private set; }

    public void Reset()
    {
        Result = null;
        ExceptionToThrow = null;
        Calls = 0;
        RequestedCurrentUserId = null;
        RequestedOtherUserId = null;
        PageResult = new ConversationPageResponse([], null);
        UserPageResult = new UserPageResponse([], null);
        RequestedQuery = null;
        RequestedAfterUserId = null;
        RequestedOffset = null;
        RequestedPageSize = null;
    }

    public Task<UserPageResponse> SearchUsersAsync(
        long currentUserId, string query, long? afterUserId, int pageSize, CancellationToken cancellationToken)
    {
        Calls++;
        RequestedCurrentUserId = currentUserId;
        RequestedQuery = query;
        RequestedAfterUserId = afterUserId;
        RequestedPageSize = pageSize;
        return Task.FromResult(UserPageResult);
    }

    public Task<ConversationPageResponse> ListConversationsAsync(
        long currentUserId, int offset, int pageSize, CancellationToken cancellationToken)
    {
        Calls++;
        RequestedCurrentUserId = currentUserId;
        RequestedOffset = offset;
        RequestedPageSize = pageSize;
        return Task.FromResult(PageResult);
    }

    public Task<DirectConversationResult> CreateOrGetDirectConversationAsync(
        long currentUserId, long otherUserId, CancellationToken cancellationToken)
    {
        Calls++;
        RequestedCurrentUserId = currentUserId;
        RequestedOtherUserId = otherUserId;
        if (ExceptionToThrow is not null)
        {
            throw ExceptionToThrow;
        }

        return Task.FromResult(Result!);
    }
}
