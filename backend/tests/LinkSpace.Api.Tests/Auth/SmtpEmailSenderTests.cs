using System.Net;
using System.Net.Sockets;
using System.Text;
using LinkSpace.Api.Auth;
using Microsoft.Extensions.Options;

namespace LinkSpace.Api.Tests.Auth;

public sealed class SmtpEmailSenderTests
{
    [Fact]
    public async Task SendVerificationEmailAsync_SendsMultipartEmailToConfiguredRecipient()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var smtpTask = CaptureMessageAsync(listener, timeout.Token);
        var sender = new SmtpEmailSender(Options.Create(new SmtpOptions
        {
            Host = IPAddress.Loopback.ToString(),
            Port = ((IPEndPoint)listener.LocalEndpoint).Port,
            FromAddress = "noreply@example.com",
            FromName = "LinkSpace Test",
            EnableSsl = false
        }));

        await sender.SendVerificationEmailAsync(
            "user@example.com",
            "Test User",
            "https://linkspace.test/verify?token=test-token",
            timeout.Token);

        var captured = await smtpTask;

        Assert.Equal("RCPT TO:<user@example.com>", captured.RecipientCommand);
        Assert.Contains("multipart/alternative", captured.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("", "noreply@example.com")]
    [InlineData("localhost", "")]
    public async Task SendVerificationEmailAsync_ReportsMissingSmtpSettingsAsDeliveryFailure(
        string host,
        string fromAddress)
    {
        var sender = new SmtpEmailSender(Options.Create(new SmtpOptions
        {
            Host = host,
            FromAddress = fromAddress
        }));

        await Assert.ThrowsAsync<EmailDeliveryException>(() =>
            sender.SendVerificationEmailAsync(
                "user@example.com",
                "Test User",
                "https://linkspace.test/verify?token=test-token",
                CancellationToken.None));
    }

    [Theory]
    [InlineData("invalid-from-address", "user@example.com")]
    [InlineData("noreply@example.com", "invalid-recipient-address")]
    public async Task SendVerificationEmailAsync_ReportsInvalidEmailAddressesAsDeliveryFailure(
        string fromAddress,
        string recipientAddress)
    {
        var sender = new SmtpEmailSender(Options.Create(new SmtpOptions
        {
            Host = "localhost",
            Port = 25,
            FromAddress = fromAddress
        }));

        await Assert.ThrowsAsync<EmailDeliveryException>(() =>
            sender.SendVerificationEmailAsync(
                recipientAddress,
                "Test User",
                "https://linkspace.test/verify?token=test-token",
                CancellationToken.None));
    }

    private static async Task<CapturedMessage> CaptureMessageAsync(
        TcpListener listener,
        CancellationToken cancellationToken)
    {
        using var client = await listener.AcceptTcpClientAsync(cancellationToken);
        await using var stream = client.GetStream();
        using var reader = new StreamReader(stream, Encoding.ASCII, leaveOpen: true);
        using var writer = new StreamWriter(stream, Encoding.ASCII, leaveOpen: true)
        {
            AutoFlush = true,
            NewLine = "\r\n"
        };
        var message = new StringBuilder();
        string? recipientCommand = null;

        await writer.WriteLineAsync("220 test.local ESMTP");
        while (await reader.ReadLineAsync(cancellationToken) is { } command)
        {
            if (command.StartsWith("EHLO ", StringComparison.OrdinalIgnoreCase))
            {
                await writer.WriteLineAsync("250-test.local");
                await writer.WriteLineAsync("250 SIZE 1048576");
            }
            else if (command.StartsWith("MAIL FROM:", StringComparison.OrdinalIgnoreCase))
            {
                await writer.WriteLineAsync("250 Sender accepted");
            }
            else if (command.StartsWith("RCPT TO:", StringComparison.OrdinalIgnoreCase))
            {
                recipientCommand = command;
                await writer.WriteLineAsync("250 Recipient accepted");
            }
            else if (string.Equals(command, "DATA", StringComparison.OrdinalIgnoreCase))
            {
                await writer.WriteLineAsync("354 End data with <CR><LF>.<CR><LF>");
                while (await reader.ReadLineAsync(cancellationToken) is { } line &&
                       !string.Equals(line, ".", StringComparison.Ordinal))
                {
                    message.AppendLine(line.StartsWith("..", StringComparison.Ordinal)
                        ? line[1..]
                        : line);
                }

                await writer.WriteLineAsync("250 Message accepted");
            }
            else if (string.Equals(command, "QUIT", StringComparison.OrdinalIgnoreCase))
            {
                await writer.WriteLineAsync("221 Bye");
                return new CapturedMessage(recipientCommand ?? string.Empty, message.ToString());
            }
            else
            {
                await writer.WriteLineAsync("250 OK");
            }
        }

        throw new InvalidOperationException("The SMTP client disconnected before completing the message.");
    }

    private sealed record CapturedMessage(string RecipientCommand, string Message);
}
