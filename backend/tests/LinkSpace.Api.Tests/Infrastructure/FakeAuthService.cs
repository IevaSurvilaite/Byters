using LinkSpace.Api.Auth;

namespace LinkSpace.Api.Tests.Infrastructure;

public sealed class FakeAuthService : IAuthService
{
    public bool RegisterResult { get; set; } = true;
    public Exception? RegisterException { get; set; }
    public LoginResult LoginResult { get; set; } = new(LoginStatus.InvalidCredentials, null);
    public LoginResponse? ConfirmationResult { get; set; }
    public Exception? VerificationEmailException { get; set; }
    public AuthenticatedUserResponse? UserResult { get; set; }
    public int RegisterCalls { get; private set; }
    public int LoginCalls { get; private set; }
    public int GetUserCalls { get; private set; }
    public int ConfirmationCalls { get; private set; }
    public int VerificationEmailCalls { get; private set; }
    public int RevokeSessionCalls { get; private set; }
    public Guid? RevokedSessionId { get; private set; }
    public long? RequestedUserId { get; private set; }

    public void Reset()
    {
        RegisterResult = true;
        RegisterException = null;
        LoginResult = new LoginResult(LoginStatus.InvalidCredentials, null);
        ConfirmationResult = null;
        VerificationEmailException = null;
        UserResult = null;
        RegisterCalls = 0;
        LoginCalls = 0;
        GetUserCalls = 0;
        ConfirmationCalls = 0;
        VerificationEmailCalls = 0;
        RevokeSessionCalls = 0;
        RevokedSessionId = null;
        RequestedUserId = null;
    }

    public Task<bool> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        RegisterCalls++;
        if (RegisterException is not null)
        {
            throw RegisterException;
        }

        return Task.FromResult(RegisterResult);
    }

    public Task<LoginResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        LoginCalls++;
        return Task.FromResult(LoginResult);
    }

    public Task<AuthenticatedUserResponse?> GetUserAsync(
        long userId,
        CancellationToken cancellationToken)
    {
        GetUserCalls++;
        RequestedUserId = userId;
        return Task.FromResult(UserResult);
    }

    public Task<LoginResponse?> ConfirmEmailAsync(string token, CancellationToken cancellationToken)
    {
        ConfirmationCalls++;
        return Task.FromResult(ConfirmationResult);
    }

    public Task RequestVerificationEmailAsync(string email, CancellationToken cancellationToken)
    {
        VerificationEmailCalls++;
        if (VerificationEmailException is not null)
        {
            throw VerificationEmailException;
        }

        return Task.CompletedTask;
    }

    public Task RevokeSessionAsync(Guid sessionId, CancellationToken cancellationToken)
    {
        RevokeSessionCalls++;
        RevokedSessionId = sessionId;
        return Task.CompletedTask;
    }
}
