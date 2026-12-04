using Schuelerfirma.Api.Application.Email;

namespace Schuelerfirma.Api.Infrastructure.Email;

/// <summary>
/// Stand-in for the mail server in Development without <c>Smtp:Host</c>: writes the mail to the log instead of sending
/// it. Only the recipient (the contact address of the student company) and the length of the text are logged: reply-to,
/// subject and text come from the visitor and never appear in a log. The content of a mail can be seen in the tests.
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

        logger.LogInformation(
            "Mail to {To} ({Length} characters of text) only logged, not sent (no Smtp:Host configured)",
            message.To, message.Body.Length);
        return Task.CompletedTask;
    }
}
