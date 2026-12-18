using System.Globalization;
using System.Text;
using Schuelerfirma.Api.Application.Email;
using Schuelerfirma.Api.Domain;

namespace Schuelerfirma.Api.Application.ContactRequests;

/// <summary>
/// Builds the notification mail of a contact request. Called only when the mail is sent, so the text always comes
/// from the stored request and the recipient is the contact address valid at that moment.
/// </summary>
public static class ContactRequestEmailComposer
{
    private static readonly TimeZoneInfo? GermanTime = FindGermanTime();

    /// <summary>
    /// The mail to <paramref name="contactEmail"/>: plain text, the visitor only as Reply-To (answering the mail
    /// answers the visitor), never as sender. Line breaks the visitor put into single-line fields are replaced, so
    /// nothing can end up as a header line.
    /// </summary>
    public static EmailMessage Compose(ContactRequest request, string contactEmail)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(contactEmail);

        var subject = SingleLine(request.Subject);
        var body = new StringBuilder()
            .AppendLine("Über das Kontaktformular der Webseite ist eine neue Anfrage eingegangen.")
            .AppendLine()
            .Append("Name: ").Append(SingleLine(request.FirstName)).Append(' ').AppendLine(SingleLine(request.LastName))
            .Append("E-Mail: ").AppendLine(SingleLine(request.Email))
            .Append("Eingegangen: ").AppendLine(FormatTime(request.CreatedAt))
            .Append("Betreff: ").AppendLine(subject)
            .AppendLine()
            .AppendLine("Nachricht:")
            .AppendLine(request.Message)
            .AppendLine()
            .AppendLine("-- ")
            .AppendLine("Eine Antwort auf diese Mail geht direkt an die Absenderin bzw. den Absender der Anfrage.")
            .Append("Anfrage Nr. ").Append(request.ContactRequestId.ToString(CultureInfo.InvariantCulture))
            .AppendLine(" im Verwaltungsbereich der Webseite.")
            .ToString();

        return new EmailMessage(
            To: contactEmail,
            ReplyTo: SingleLine(request.Email),
            Subject: $"Kontaktanfrage: {subject}",
            Body: body);
    }

    private static string SingleLine(string value) =>
        string.Create(value.Length, value, static (span, source) =>
        {
            for (var i = 0; i < span.Length; i++)
            {
                span[i] = char.IsControl(source[i]) ? ' ' : source[i];
            }
        });

    private static string FormatTime(DateTime utc)
    {
        utc = DateTime.SpecifyKind(utc, DateTimeKind.Utc);
        return GermanTime is null
            ? utc.ToString("dd.MM.yyyy, HH:mm 'Uhr (UTC)'", CultureInfo.InvariantCulture)
            : TimeZoneInfo.ConvertTimeFromUtc(utc, GermanTime).ToString("dd.MM.yyyy, HH:mm 'Uhr'", CultureInfo.InvariantCulture);
    }

    // Containers without time zone data fall back to UTC instead of failing.
    private static TimeZoneInfo? FindGermanTime()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Europe/Berlin");
        }
        catch (Exception exception) when (exception is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            return null;
        }
    }
}
