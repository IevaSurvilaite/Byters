namespace LinkSpace.Api.Auth;

public interface IEmailSender
{
    Task SendVerificationEmailAsync(
        string email,
        string displayName,
        string verificationLink,
        CancellationToken cancellationToken);
}
