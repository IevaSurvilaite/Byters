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

    public void Reset()
    {
        Result = null;
        ExceptionToThrow = null;
        Calls = 0;
        RequestedCurrentUserId = null;
        RequestedOtherUserId = null;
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
