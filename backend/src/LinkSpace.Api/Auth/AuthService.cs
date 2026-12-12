using System.Security.Cryptography;
using System.Text;
using LinkSpace.Api.Data;
using LinkSpace.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Options;
using Npgsql;

namespace LinkSpace.Api.Auth;

public sealed class AuthService(
    AppDbContext db,
    IEmailSender emailSender,
    IOptions<AuthOptions> options) : IAuthService
{
    public async Task<bool> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken)
    {
        var normalizedEmail = NormalizeEmail(request.Email);
        if (await db.Users.AnyAsync(
                user => user.NormalizedEmail == normalizedEmail,
                cancellationToken))
        {
            return false;
        }

        var now = DateTimeOffset.UtcNow;
        var (passwordHash, passwordSalt) = PasswordHasher.Hash(request.Password);
        var (verificationToken, tokenHash) = CreateToken();
        var user = new User
        {
            Email = request.Email,
            NormalizedEmail = normalizedEmail,
            DisplayName = request.DisplayName.Trim(),
            PasswordHash = passwordHash,
            PasswordSalt = passwordSalt
        };

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        db.Users.Add(user);
        db.EmailVerificationTokens.Add(new EmailVerificationToken
        {
            User = user,
            TokenHash = tokenHash,
            CreatedAt = now,
            ExpiresAt = now.AddHours(24)
        });

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsEmailUniqueViolation(exception))
        {
            return false;
        }

        await transaction.CommitAsync(cancellationToken);
        await emailSender.SendVerificationEmailAsync(
            user.Email,
            user.DisplayName,
            BuildVerificationLink(verificationToken),
            cancellationToken);

        return true;
    }

    public async Task<LoginResult> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken)
    {
        var normalizedEmail = NormalizeEmail(request.Email);
        var user = await db.Users.AsNoTracking()
            .SingleOrDefaultAsync(
                candidate => candidate.NormalizedEmail == normalizedEmail,
                cancellationToken);

        if (user is null ||
            !PasswordHasher.Verify(request.Password, user.PasswordHash, user.PasswordSalt))
        {
            return new LoginResult(LoginStatus.InvalidCredentials, null);
        }

        if (user.EmailVerifiedAt is null)
        {
            return new LoginResult(LoginStatus.EmailNotVerified, null);
        }

        return new LoginResult(
            LoginStatus.Success,
            await CreateSessionAsync(user, cancellationToken));
    }

    public async Task<AuthenticatedUserResponse?> GetUserAsync(
        long userId,
        CancellationToken cancellationToken)
    {
        return await db.Users.AsNoTracking()
            .Where(user => user.Id == userId)
            .Select(user => new AuthenticatedUserResponse(
                user.Id,
                user.Email,
                user.DisplayName,
                user.CreatedAt))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<LoginResponse?> ConfirmEmailAsync(
        string token,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return null;
        }

        var tokenHash = HashToken(token);
        var tokenIdentity = await db.EmailVerificationTokens.AsNoTracking()
            .Where(candidate => candidate.TokenHash == tokenHash)
            .Select(candidate => new { candidate.Id, candidate.UserId })
            .SingleOrDefaultAsync(cancellationToken);
        if (tokenIdentity is null)
        {
            return null;
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await LockUserAsync(tokenIdentity.UserId, cancellationToken);
        await LockVerificationTokenAsync(tokenIdentity.Id, cancellationToken);

        var verification = await db.EmailVerificationTokens
            .Include(candidate => candidate.User)
            .SingleOrDefaultAsync(candidate => candidate.Id == tokenIdentity.Id, cancellationToken);
        var now = DateTimeOffset.UtcNow;
        if (verification is null ||
            verification.UsedAt is not null ||
            verification.InvalidatedAt is not null ||
            verification.ExpiresAt <= now)
        {
            return null;
        }

        verification.UsedAt = now;
        verification.User.EmailVerifiedAt ??= now;
        await db.EmailVerificationTokens
            .Where(candidate =>
                candidate.UserId == verification.UserId &&
                candidate.Id != verification.Id &&
                candidate.UsedAt == null &&
                candidate.InvalidatedAt == null)
            .ExecuteUpdateAsync(
                update => update.SetProperty(candidate => candidate.InvalidatedAt, now),
                cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        var loginResponse = await CreateSessionAsync(verification.User, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return loginResponse;
    }

    public async Task RequestVerificationEmailAsync(
        string email,
        CancellationToken cancellationToken)
    {
        var normalizedEmail = NormalizeEmail(email);
        var userId = await db.Users.AsNoTracking()
            .Where(candidate =>
                candidate.NormalizedEmail == normalizedEmail &&
                candidate.EmailVerifiedAt == null)
            .Select(candidate => (long?)candidate.Id)
            .SingleOrDefaultAsync(cancellationToken);
        if (userId is null)
        {
            return;
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await LockUserAsync(userId.Value, cancellationToken);
        var user = await db.Users.SingleOrDefaultAsync(
            candidate => candidate.Id == userId,
            cancellationToken);
        if (user is null || user.EmailVerifiedAt is not null)
        {
            await transaction.CommitAsync(cancellationToken);
            return;
        }

        var now = DateTimeOffset.UtcNow;
        var resendCutoff = now.AddDays(-1);
        var optionsValue = options.Value;
        var recentCount = await db.EmailVerificationTokens.CountAsync(
            candidate => candidate.UserId == user.Id && candidate.CreatedAt >= resendCutoff,
            cancellationToken);
        var lastRequestAt = await db.EmailVerificationTokens
            .Where(candidate => candidate.UserId == user.Id)
            .MaxAsync(candidate => (DateTimeOffset?)candidate.CreatedAt, cancellationToken);

        if (recentCount >= optionsValue.VerificationResendMaxPerDay ||
            (lastRequestAt is not null &&
             lastRequestAt.Value.AddSeconds(optionsValue.VerificationResendCooldownSeconds) > now))
        {
            await transaction.CommitAsync(cancellationToken);
            return;
        }

        await db.EmailVerificationTokens
            .Where(candidate =>
                candidate.UserId == user.Id &&
                candidate.UsedAt == null &&
                candidate.InvalidatedAt == null)
            .ExecuteUpdateAsync(
                update => update.SetProperty(candidate => candidate.InvalidatedAt, now),
                cancellationToken);

        var (verificationToken, tokenHash) = CreateToken();
        db.EmailVerificationTokens.Add(new EmailVerificationToken
        {
            UserId = user.Id,
            TokenHash = tokenHash,
            CreatedAt = now,
            ExpiresAt = now.AddHours(24)
        });
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        await emailSender.SendVerificationEmailAsync(
            user.Email,
            user.DisplayName,
            BuildVerificationLink(verificationToken),
            cancellationToken);
    }

    public async Task RevokeSessionAsync(Guid sessionId, CancellationToken cancellationToken)
    {
        await db.AuthenticationSessions
            .Where(session => session.Id == sessionId)
            .ExecuteDeleteAsync(cancellationToken);
    }

    private async Task<LoginResponse> CreateSessionAsync(
        User user,
        CancellationToken cancellationToken)
    {
        var rawToken = CreateTokenValue();
        var expiresAt = DateTimeOffset.UtcNow.AddDays(options.Value.SessionLifetimeDays);
        db.AuthenticationSessions.Add(new AuthenticationSession
        {
            UserId = user.Id,
            TokenHash = HashToken(rawToken),
            ExpiresAt = expiresAt
        });
        await db.SaveChangesAsync(cancellationToken);

        return new LoginResponse(
            rawToken,
            "Bearer",
            expiresAt,
            new AuthenticatedUserResponse(
                user.Id,
                user.Email,
                user.DisplayName,
                user.CreatedAt));
    }

    private async Task LockUserAsync(long userId, CancellationToken cancellationToken)
    {
        await using var command = db.Database.GetDbConnection().CreateCommand();
        command.Transaction = db.Database.CurrentTransaction!.GetDbTransaction();
        command.CommandText = "SELECT 1 FROM users WHERE \"Id\" = @userId FOR UPDATE";
        var parameter = command.CreateParameter();
        parameter.ParameterName = "userId";
        parameter.Value = userId;
        command.Parameters.Add(parameter);
        await command.ExecuteScalarAsync(cancellationToken);
    }

    private async Task LockVerificationTokenAsync(
        long tokenId,
        CancellationToken cancellationToken)
    {
        await using var command = db.Database.GetDbConnection().CreateCommand();
        command.Transaction = db.Database.CurrentTransaction!.GetDbTransaction();
        command.CommandText =
            "SELECT 1 FROM email_verification_tokens WHERE \"Id\" = @tokenId FOR UPDATE";
        var parameter = command.CreateParameter();
        parameter.ParameterName = "tokenId";
        parameter.Value = tokenId;
        command.Parameters.Add(parameter);
        await command.ExecuteScalarAsync(cancellationToken);
    }

    private string BuildVerificationLink(string token)
    {
        var builder = new UriBuilder(options.Value.EmailVerificationBaseUrl);
        var existingQuery = builder.Query.TrimStart('?');
        var tokenParameter = $"token={Uri.EscapeDataString(token)}";
        builder.Query = string.IsNullOrEmpty(existingQuery)
            ? tokenParameter
            : $"{existingQuery}&{tokenParameter}";
        return builder.Uri.ToString();
    }

    private static string NormalizeEmail(string email) => email.ToUpperInvariant();

    private static (string RawToken, string TokenHash) CreateToken()
    {
        var rawToken = CreateTokenValue();
        return (rawToken, HashToken(rawToken));
    }

    private static string CreateTokenValue() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');

    private static string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private static bool IsEmailUniqueViolation(DbUpdateException exception) =>
        exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: "IX_users_NormalizedEmail"
        };
}
