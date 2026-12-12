namespace LinkSpace.Api.Auth;

public interface IAuthService
{
    Task<bool> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken);
    Task<LoginResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken);
    Task<AuthenticatedUserResponse?> GetUserAsync(long userId, CancellationToken cancellationToken);
    Task<LoginResponse?> ConfirmEmailAsync(string token, CancellationToken cancellationToken);
    Task RequestVerificationEmailAsync(string email, CancellationToken cancellationToken);
    Task RevokeSessionAsync(Guid sessionId, CancellationToken cancellationToken);
}

public enum LoginStatus
{
    Success,
    InvalidCredentials,
    EmailNotVerified
}

public sealed record LoginResult(LoginStatus Status, LoginResponse? Response);
