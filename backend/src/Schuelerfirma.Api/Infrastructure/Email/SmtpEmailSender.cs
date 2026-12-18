using System.Net.Security;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using Schuelerfirma.Api.Application.Email;

namespace Schuelerfirma.Api.Infrastructure.Email;

/// <summary>
/// Sends mails through the configured mail server with MailKit (MIT license). Opens one connection per mail: there are
/// only a few mails a day, and no connection is kept open between them.
/// </summary>
public sealed class SmtpEmailSender(IOptions<SmtpOptions> options) : IEmailSender
{
    /// <summary>
    /// Only for tests against a local test mail server with its own certificate. <c>null</c> (always in the
    /// application) keeps MailKit's check against the trusted certificates of the system.
    /// </summary>
    internal RemoteCertificateValidationCallback? ServerCertificateValidation { get; init; }

    /// <inheritdoc />
    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        var settings = options.Value;
        using var mime = CreateMessage(message, settings);

        using var client = new SmtpClient { Timeout = (int)settings.Timeout.TotalMilliseconds };
        if (ServerCertificateValidation is not null)
        {
            client.ServerCertificateValidationCallback = ServerCertificateValidation;
        }

        await client.ConnectAsync(settings.Host!, settings.Port, ToSocketOptions(settings.Security), cancellationToken);
        if (!string.IsNullOrEmpty(settings.Username))
        {
            await client.AuthenticateAsync(settings.Username, settings.Password ?? string.Empty, cancellationToken);
        }

        await client.SendAsync(new SendRequest(mime), cancellationToken);

        // The mail is with the server now. Neither a shutdown nor a failing QUIT may turn that into an error, otherwise
        // the delivery would send the mail a second time.
        try
        {
            await client.DisconnectAsync(quit: true, CancellationToken.None);
        }
        catch (Exception exception) when (exception is IOException or ProtocolException or CommandException
                                              or System.Net.Sockets.SocketException or TimeoutException)
        {
            // Nothing to do: the connection is closed by disposing the client.
        }
    }

    /// <summary>
    /// Builds the MIME message: sender always <see cref="SmtpOptions.From"/>, the visitor only as Reply-To, body as
    /// <c>text/plain</c> in UTF-8.
    /// </summary>
    /// <exception cref="ArgumentException">A header value contains a line break or the recipient is invalid.</exception>
    internal static MimeMessage CreateMessage(EmailMessage message, SmtpOptions settings)
    {
        ArgumentNullException.ThrowIfNull(message);
        if (!message.HasSafeHeaders)
        {
            throw new ArgumentException("Header values must be single lines.", nameof(message));
        }

        var mime = new MimeMessage();
        mime.From.Add(new MailboxAddress(settings.FromName, settings.From ?? throw new InvalidOperationException("Smtp:From is not set.")));
        mime.To.Add(MailAddressRules.TryParsePlain(message.To, out var to)
            ? to
            : throw new ArgumentException("Not a plain e-mail address.", nameof(message)));
        // The visitor's address was validated by the form, but MailKit may read exotic spellings differently. Then the
        // mail goes out without Reply-To instead of not at all; the address is also in the text.
        if (message.ReplyTo is not null && MailAddressRules.TryParsePlain(message.ReplyTo, out var replyTo))
        {
            mime.ReplyTo.Add(replyTo);
        }

        mime.Subject = message.Subject;
        mime.Body = new TextPart(MimeKit.Text.TextFormat.Plain) { Text = message.Body };
        return mime;
    }

    private static SecureSocketOptions ToSocketOptions(SmtpSecurity security) => security switch
    {
        SmtpSecurity.SslOnConnect => SecureSocketOptions.SslOnConnect,
        SmtpSecurity.None => SecureSocketOptions.None,
        _ => SecureSocketOptions.StartTls,
    };
}
