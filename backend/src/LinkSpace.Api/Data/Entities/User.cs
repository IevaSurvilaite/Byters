namespace LinkSpace.Api.Data.Entities;

public sealed class User
{
    public long Id { get; set; }
    public required string Email { get; set; }
    public required string NormalizedEmail { get; set; }
    public required string DisplayName { get; set; }
    public required string PasswordHash { get; set; }
    public required string PasswordSalt { get; set; }
    public DateTimeOffset? EmailVerifiedAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>Set when the account is deleted; personal data is removed at the same time.</summary>
    public DateTimeOffset? DeletedAt { get; set; }
}
