using LinkSpace.Api.Accounts;

namespace LinkSpace.Api.Tests.Accounts;

/// <summary>Service stub for endpoint tests.</summary>
public sealed class FakeAccountService : IAccountService
{
    public int Calls { get; private set; }
    public long? DeletedUserId { get; private set; }

    public void Reset()
    {
        Calls = 0;
        DeletedUserId = null;
    }

    public Task DeleteAccountAsync(long userId, CancellationToken cancellationToken)
    {
        Calls++;
        DeletedUserId = userId;
        return Task.CompletedTask;
    }
}
