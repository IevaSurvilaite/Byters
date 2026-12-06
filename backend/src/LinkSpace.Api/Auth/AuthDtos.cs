using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace LinkSpace.Api.Auth;

/// <summary>Payload for creating an unverified account.</summary>
public sealed record RegisterRequest
{
    [Required, StringLength(254)]
    public required string Email { get; init; }

    [Required, StringLength(50, MinimumLength = 2)]
    [JsonPropertyName("display_name")]
    public required string DisplayName { get; init; }

    [Required, MinLength(8)]
    public required string Password { get; init; }
}

/// <summary>Payload for signing in to a verified account.</summary>
public sealed record LoginRequest
{
    [Required, StringLength(254)]
    public required string Email { get; init; }

    [Required, MinLength(8)]
    public required string Password { get; init; }
}

/// <summary>Payload for requesting a new verification email.</summary>
public sealed record ResendVerificationRequest
{
    [Required, StringLength(254)]
    public required string Email { get; init; }
}

/// <summary>Confirms that registration has started and an email was sent.</summary>
public sealed record RegistrationResponse(string Message);

/// <summary>Represents the authenticated user without password credentials.</summary>
public sealed record AuthenticatedUserResponse(
    long Id,
    string Email,
    [property: JsonPropertyName("display_name")] string DisplayName,
    [property: JsonPropertyName("created_at")] DateTimeOffset CreatedAt);

/// <summary>Contains a bearer session token returned after sign-in.</summary>
public sealed record LoginResponse(
    [property: JsonPropertyName("access_token")]
    string AccessToken,
    [property: JsonPropertyName("token_type")]
    string TokenType,
    [property: JsonPropertyName("expires_at")]
    DateTimeOffset ExpiresAt,
    AuthenticatedUserResponse User);
