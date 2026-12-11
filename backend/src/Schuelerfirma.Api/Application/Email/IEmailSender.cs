namespace Schuelerfirma.Api.Application.Email;

/// <summary>
/// Hands a mail over to the mail server. Only the outbox delivery (<c>ContactRequestEmailDispatcher</c>) calls it, never
/// a request of a visitor, so a slow or unreachable mail server never delays an answer.
/// </summary>
public interface IEmailSender
{
    /// <summary>Sends <paramref name="message"/> from the configured sender address.</summary>
    /// <exception cref="ArgumentException">A header value of <paramref name="message"/> contains a line break.</exception>
    /// <exception cref="Exception">Any other exception means the mail was not sent and may be tried again.</exception>
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
}
