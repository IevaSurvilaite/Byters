namespace LinkSpace.Api.Auth;

public interface IEmailSender
{
    Task SendVerificationEmailAsync(
        string email,
        string displayName,
        string verificationLink,
        CancellationToken cancellationToken);
}

public sealed class EmailDeliveryException(
    string message,
    Exception? innerException = null) : Exception(message, innerException);
