namespace Schuelerfirma.Api.Application.Email;

/// <summary>
/// A plain-text mail. The sender is never part of the message: it is always the fixed address of the student company
/// (<c>Smtp:From</c>), so the form cannot be used to send mails in someone else's name.
/// </summary>
/// <param name="To">Recipient address.</param>
/// <param name="ReplyTo">Address that answers go to (the visitor), or <c>null</c>.</param>
/// <param name="Subject">Subject; a single line.</param>
/// <param name="Body">Plain-text body; never HTML.</param>
public sealed record EmailMessage(string To, string? ReplyTo, string Subject, string Body)
{
    /// <summary>
    /// Whether every header value (recipient, reply-to, subject) is a single line without control characters, so it
    /// cannot add header lines of its own.
    /// </summary>
    public bool HasSafeHeaders =>
        IsSingleLine(To) && (ReplyTo is null || IsSingleLine(ReplyTo)) && IsSingleLine(Subject);

    private static bool IsSingleLine(string value) => !value.Any(char.IsControl);
}
