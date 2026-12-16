using System.Net;
using System.Net.Mail;
using System.Net.Sockets;
using System.Text.Encodings.Web;
using Microsoft.Extensions.Options;

namespace LinkSpace.Api.Auth;

public sealed class SmtpEmailSender(IOptions<SmtpOptions> options) : IEmailSender
{
    public async Task SendVerificationEmailAsync(
        string email,
        string displayName,
        string verificationLink,
        CancellationToken cancellationToken)
    {
        var settings = options.Value;
        if (string.IsNullOrWhiteSpace(settings.Host) ||
            string.IsNullOrWhiteSpace(settings.FromAddress))
        {
            throw new EmailDeliveryException(
                "Configure Email:Smtp:Host and Email:Smtp:FromAddress before sending email.");
        }

        try
        {
            using var message = new MailMessage
            {
                From = new MailAddress(settings.FromAddress, settings.FromName),
                Subject = "Patvirtinkite savo LinkSpace el. pašto adresą",
                Body = $"Sveiki, {displayName},\n\nPatvirtinkite savo el. pašto adresą atidarę šią nuorodą:\n{verificationLink}\n\nNuoroda galioja 24 valandas.",
                IsBodyHtml = false
            };
            message.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(
                $"<p>Sveiki, {HtmlEncoder.Default.Encode(displayName)},</p><p><a href=\"{HtmlEncoder.Default.Encode(verificationLink)}\">Patvirtinti LinkSpace el. pašto adresą</a></p><p>Nuoroda galioja 24 valandas.</p>",
                null,
                "text/html"));
            message.To.Add(new MailAddress(email));

            using var client = new SmtpClient(settings.Host, settings.Port)
            {
                EnableSsl = settings.EnableSsl,
                DeliveryMethod = SmtpDeliveryMethod.Network,
                UseDefaultCredentials = false
            };

            if (!string.IsNullOrWhiteSpace(settings.Username))
            {
                client.Credentials = new NetworkCredential(settings.Username, settings.Password);
            }

            await client.SendMailAsync(message, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (SmtpException exception)
        {
            throw new EmailDeliveryException("Failed to send the verification email.", exception);
        }
        catch (FormatException exception)
        {
            throw new EmailDeliveryException("The SMTP email address configuration is invalid.", exception);
        }
        catch (ArgumentException exception)
        {
            throw new EmailDeliveryException("The SMTP configuration is invalid.", exception);
        }
        catch (InvalidOperationException exception)
        {
            throw new EmailDeliveryException("The SMTP client is not configured correctly.", exception);
        }
        catch (SocketException exception)
        {
            throw new EmailDeliveryException("Could not connect to the SMTP server.", exception);
        }
        catch (IOException exception)
        {
            throw new EmailDeliveryException("Failed to communicate with the SMTP server.", exception);
        }
    }
}
