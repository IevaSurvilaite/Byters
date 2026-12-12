namespace LinkSpace.Api.Auth;

public sealed class AuthOptions
{
    public string EmailVerificationBaseUrl { get; set; } =
        "http://localhost:8081";
    public int VerificationResendCooldownSeconds { get; set; } = 60;
    public int VerificationResendMaxPerDay { get; set; } = 5;
    public int SessionLifetimeDays { get; set; } = 30;
}

public sealed class SmtpOptions
{
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 587;
    public string? Username { get; set; }
    public string? Password { get; set; }
    public string FromAddress { get; set; } = string.Empty;
    public string FromName { get; set; } = "LinkSpace";
    public bool EnableSsl { get; set; } = true;
}
