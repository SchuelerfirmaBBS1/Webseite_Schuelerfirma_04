using MimeKit;
using Schuelerfirma.Api.Application.ContactRequests;
using Schuelerfirma.Api.Application.Email;
using Schuelerfirma.Api.Domain;
using Schuelerfirma.Api.Infrastructure.Email;

namespace Schuelerfirma.Api.Tests.ContactRequests;

public class ContactRequestEmailMessageTests
{
    private static readonly SmtpOptions Smtp = new()
    {
        Host = "smtp.example.test",
        From = "webseite@schuelerfirma.example",
        FromName = "Webseite Schülerfirma",
    };

    private static ContactRequest Request(string subject = "Frage zum Kiosk", string email = "erika@example.test") => new()
    {
        ContactRequestId = 42,
        FirstName = "Erika",
        LastName = "Mustermann",
        Email = email,
        Subject = subject,
        Message = "Hallo,\nhabt ihr morgen geöffnet?\n\nViele Grüße",
        CreatedAt = new DateTime(2026, 12, 1, 13, 5, 0, DateTimeKind.Utc),
    };

    [Fact]
    public void Compose_BuildsAPlainTextMail_WithAllFieldsOfTheRequest()
    {
        var mail = ContactRequestEmailComposer.Compose(Request(), "info@schuelerfirma.example");

        Assert.Equal("info@schuelerfirma.example", mail.To);
        Assert.Equal("erika@example.test", mail.ReplyTo);
        Assert.Equal("Kontaktanfrage: Frage zum Kiosk", mail.Subject);
        Assert.Contains("Name: Erika Mustermann", mail.Body);
        Assert.Contains("E-Mail: erika@example.test", mail.Body);
        Assert.Contains("Betreff: Frage zum Kiosk", mail.Body);
        Assert.Contains("Hallo,\nhabt ihr morgen geöffnet?\n\nViele Grüße", mail.Body);
        Assert.Contains("Anfrage Nr. 42", mail.Body);
        Assert.Matches(@"Eingegangen: 01\.12\.2026, 14:05 Uhr|Eingegangen: 01\.12\.2026, 13:05 Uhr \(UTC\)", mail.Body);
        Assert.True(mail.HasSafeHeaders);
    }

    [Fact]
    public void Compose_ReplacesLineBreaksInSingleLineFields()
    {
        var mail = ContactRequestEmailComposer.Compose(Request(subject: "Hallo\r\nBcc: opfer@example.test"), "info@schuelerfirma.example");

        Assert.True(mail.HasSafeHeaders);
        Assert.Equal("Kontaktanfrage: Hallo  Bcc: opfer@example.test", mail.Subject);
    }

    [Fact]
    public void CreateMessage_UsesTheFixedSender_AndTheVisitorOnlyAsReplyTo()
    {
        var mail = ContactRequestEmailComposer.Compose(Request(), "info@schuelerfirma.example");

        using var mime = SmtpEmailSender.CreateMessage(mail, Smtp);

        var from = Assert.Single(mime.From.Mailboxes);
        Assert.Equal("webseite@schuelerfirma.example", from.Address);
        Assert.Equal("Webseite Schülerfirma", from.Name);
        Assert.Equal("info@schuelerfirma.example", Assert.Single(mime.To.Mailboxes).Address);
        Assert.Equal("erika@example.test", Assert.Single(mime.ReplyTo.Mailboxes).Address);
        Assert.Empty(mime.Cc);
        Assert.Empty(mime.Bcc);
        Assert.Equal("Kontaktanfrage: Frage zum Kiosk", mime.Subject);
        var body = Assert.IsType<TextPart>(mime.Body);
        Assert.True(body.IsPlain);
        Assert.Contains("habt ihr morgen geöffnet?", body.Text);
    }

    [Theory]
    [InlineData("info@schuelerfirma.example\r\nBcc: opfer@example.test", "erika@example.test", "Betreff")]
    [InlineData("info@schuelerfirma.example", "erika@example.test\nBcc: opfer@example.test", "Betreff")]
    [InlineData("info@schuelerfirma.example", "erika@example.test", "Betreff\r\nBcc: opfer@example.test")]
    public void CreateMessage_RejectsLineBreaksInHeaders(string to, string replyTo, string subject) =>
        Assert.Throws<ArgumentException>(() => SmtpEmailSender.CreateMessage(new EmailMessage(to, replyTo, subject, "Text"), Smtp));

    [Theory]
    [InlineData("Max <info@schuelerfirma.example>")]
    [InlineData("a@example.test, b@example.test")]
    [InlineData("kein-adresse")]
    public void CreateMessage_RejectsRecipientsThatAreNotABareAddress(string to) =>
        Assert.Throws<ArgumentException>(() => SmtpEmailSender.CreateMessage(new EmailMessage(to, null, "Betreff", "Text"), Smtp));

    [Fact]
    public void CreateMessage_LeavesOutAReplyToThatIsNotABareAddress()
    {
        using var mime = SmtpEmailSender.CreateMessage(
            new EmailMessage("info@schuelerfirma.example", "a@example.test, b@example.test", "Betreff", "Text"), Smtp);

        Assert.Empty(mime.ReplyTo);
        Assert.Single(mime.To);
    }
}
