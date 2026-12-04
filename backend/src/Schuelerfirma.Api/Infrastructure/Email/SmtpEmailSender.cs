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
    /// <inheritdoc />
    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        var settings = options.Value;
        using var mime = CreateMessage(message, settings);

        using var client = new SmtpClient { Timeout = (int)settings.Timeout.TotalMilliseconds };
        await client.ConnectAsync(settings.Host!, settings.Port, ToSocketOptions(settings.Security), cancellationToken);
        if (!string.IsNullOrEmpty(settings.Username))
        {
            await client.AuthenticateAsync(settings.Username, settings.Password ?? string.Empty, cancellationToken);
        }

        await client.SendAsync(new SendRequest(mime), cancellationToken);
        await client.DisconnectAsync(quit: true, cancellationToken);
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
        mime.To.Add(ParseAddress(message.To, nameof(message.To)));
        // The visitor's address was validated by the form, but MailKit may read exotic spellings differently. Then the
        // mail goes out without Reply-To instead of not at all; the address is also in the text.
        if (message.ReplyTo is not null && TryParseAddress(message.ReplyTo, out var replyTo))
        {
            mime.ReplyTo.Add(replyTo);
        }

        mime.Subject = message.Subject;
        mime.Body = new TextPart(MimeKit.Text.TextFormat.Plain) { Text = message.Body };
        return mime;
    }

    // Only a bare address: no display names, groups or lists that could smuggle in further recipients.
    private static MailboxAddress ParseAddress(string address, string field) =>
        TryParseAddress(address, out var parsed) ? parsed : throw new ArgumentException("Not a plain e-mail address.", field);

    private static bool TryParseAddress(string address, out MailboxAddress parsed)
    {
        if (MailboxAddress.TryParse(address, out var candidate)
            && string.IsNullOrEmpty(candidate.Name)
            && candidate.Address == address
            && address.Contains('@'))
        {
            parsed = candidate;
            return true;
        }

        parsed = null!;
        return false;
    }

    private static SecureSocketOptions ToSocketOptions(SmtpSecurity security) => security switch
    {
        SmtpSecurity.SslOnConnect => SecureSocketOptions.SslOnConnect,
        SmtpSecurity.None => SecureSocketOptions.None,
        _ => SecureSocketOptions.StartTls,
    };
}
