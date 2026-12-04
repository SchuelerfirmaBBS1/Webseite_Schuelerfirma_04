using Schuelerfirma.Api.Application.Email;

namespace Schuelerfirma.Api.Infrastructure.Email;

/// <summary>
/// Stand-in for the mail server in Development without <c>Smtp:Host</c>: writes the mail to the log instead of sending
/// it. Only the recipient (the contact address of the student company) at Information; reply-to, subject and text
/// come from the visitor and appear only at Debug.
/// </summary>
public sealed class LoggingEmailSender(ILogger<LoggingEmailSender> logger) : IEmailSender
{
    /// <inheritdoc />
    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);
        if (!message.HasSafeHeaders)
        {
            throw new ArgumentException("Header values must be single lines.", nameof(message));
        }

        logger.LogInformation("Mail to {To} only logged, not sent (no Smtp:Host configured)", message.To);
        logger.LogDebug(
            "Logged mail: reply-to {ReplyTo}, subject {Subject}, text:\n{Body}", message.ReplyTo, message.Subject, message.Body);
        return Task.CompletedTask;
    }
}
