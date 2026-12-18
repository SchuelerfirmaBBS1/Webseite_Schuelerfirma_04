using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using Schuelerfirma.Api.Application.ContactRequests;
using Schuelerfirma.Api.Application.Email;
using Schuelerfirma.Api.Domain;
using Schuelerfirma.Api.Infrastructure.Email;
using Schuelerfirma.Api.Infrastructure.InMemory;
using Schuelerfirma.Api.Tests.Auth;

namespace Schuelerfirma.Api.Tests.ContactRequests;

public sealed class ContactRequestServiceTests : IDisposable
{
    private readonly FakeTimeProvider time = new(new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero));
    private readonly InMemoryStore store = new();
    private readonly EmailDeliverySignal signal = new();
    private readonly ListLoggerProvider logs = new();
    private readonly ILoggerFactory loggerFactory;

    public ContactRequestServiceTests() =>
        loggerFactory = LoggerFactory.Create(logging => logging.AddProvider(logs).SetMinimumLevel(LogLevel.Trace));

    public void Dispose() => loggerFactory.Dispose();

    private ContactRequestService Service() => new(
        new InMemoryContactRequestRepository(store), new MailAddressRules(), signal, time,
        loggerFactory.CreateLogger<ContactRequestService>());

    private static ContactRequestInput Valid(
        string? firstName = "Erika",
        string? lastName = "Mustermann",
        string? email = "erika@example.test",
        string? subject = "Frage zum Kiosk",
        string? message = "Habt ihr morgen geöffnet?",
        string? website = null) =>
        new(firstName, lastName, email, subject, message, website);

    // ---- accepted ----

    [Fact]
    public async Task Submit_StoresTheRequestAsNew_WithOnePendingMail_AndWakesTheDelivery()
    {
        var result = await Service().SubmitAsync(Valid());

        Assert.True(result.Accepted);
        Assert.Empty(result.Errors);
        var request = Assert.Single(store.ContactRequests);
        Assert.Equal(request.ContactRequestId, result.ContactRequestId);
        Assert.Equal(ContactRequestStatus.New, request.Status);
        Assert.Equal(time.GetUtcNow().UtcDateTime, request.CreatedAt);
        var mail = Assert.Single(await new InMemoryContactRequestEmailRepository(store).ListAsync());
        Assert.Equal((request.ContactRequestId, ContactRequestEmailStatus.Pending), (mail.ContactRequestId, mail.Status));
        Assert.True(await signal.WaitAsync(TimeSpan.FromSeconds(5), TimeProvider.System, CancellationToken.None));
    }

    [Fact]
    public async Task Submit_StoresEveryFieldTrimmed()
    {
        await Service().SubmitAsync(Valid(" Erika ", "\tMustermann ", "  erika@example.test ", " Frage ", "\n Hallo\nWelt \n"));

        var request = Assert.Single(store.ContactRequests);
        Assert.Equal(
            ("Erika", "Mustermann", "erika@example.test", "Frage", "Hallo\nWelt"),
            (request.FirstName, request.LastName, request.Email, request.Subject, request.Message));
    }

    [Fact]
    public async Task Submit_AllowsLineBreaksAndTabsInTheMessage()
    {
        var result = await Service().SubmitAsync(Valid(message: "Zeile 1\r\nZeile 2\n\tEingerückt"));

        Assert.True(result.Accepted);
        Assert.Equal("Zeile 1\r\nZeile 2\n\tEingerückt", Assert.Single(store.ContactRequests).Message);
    }

    [Fact]
    public async Task Submit_AcceptsTheMaximumLengths_CountedWithoutSurroundingSpaces()
    {
        var result = await Service().SubmitAsync(Valid(
            new string('a', ContactRequest.NameMaxLength) + " ",
            " " + new string('b', ContactRequest.NameMaxLength),
            new string('c', 64) + "@" + new string('d', 63) + "." + new string('e', 63) + "." + new string('f', 56) + ".test ",
            new string('g', ContactRequest.SubjectMaxLength) + "  ",
            new string('h', ContactRequest.MessageMaxLength) + "\n"));

        Assert.True(result.Accepted, string.Join(", ", result.Errors));
        Assert.Equal(ContactRequest.EmailMaxLength, Assert.Single(store.ContactRequests).Email.Length);
    }

    // ---- honeypot ----

    [Fact]
    public async Task Submit_WithFilledHoneypot_LooksAccepted_ButStoresNothing_AndSendsNothing()
    {
        var result = await Service().SubmitAsync(Valid(website: "https://spam.example"));

        Assert.True(result.Accepted);
        Assert.Null(result.ContactRequestId);
        Assert.Empty(store.ContactRequests);
        Assert.Empty(store.ContactRequestEmails);
        Assert.False(await signal.WaitAsync(TimeSpan.FromMilliseconds(50), TimeProvider.System, CancellationToken.None));
        Assert.Contains("honeypot", logs.AllText);
    }

    [Fact]
    public async Task Submit_WithFilledHoneypot_DoesNotEvenValidate()
    {
        var result = await Service().SubmitAsync(new ContactRequestInput(null, null, "kaputt", null, null, "x"));

        Assert.True(result.Accepted);
        Assert.Empty(store.ContactRequests);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Submit_WithAnEmptyHoneypot_StoresTheRequest(string website)
    {
        var result = await Service().SubmitAsync(Valid(website: website));

        Assert.NotNull(result.ContactRequestId);
        Assert.Single(store.ContactRequests);
    }

    // ---- invalid ----

    [Fact]
    public async Task Submit_ReportsEveryMissingField_AtOnce_AndStoresNothing()
    {
        var result = await Service().SubmitAsync(new ContactRequestInput(null, " ", "", "\t", null));

        Assert.False(result.Accepted);
        Assert.Null(result.ContactRequestId);
        Assert.Equal(
            ["FirstName", "LastName", "Email", "Subject", "Message"],
            result.Errors.Select(e => e.Field));
        Assert.Equal("Bitte einen Vornamen angeben.", result.Errors[0].Message);
        Assert.Empty(store.ContactRequests);
        Assert.False(await signal.WaitAsync(TimeSpan.FromMilliseconds(50), TimeProvider.System, CancellationToken.None));
    }

    [Fact]
    public async Task Submit_RejectsTooLongFields()
    {
        var result = await Service().SubmitAsync(Valid(
            new string('a', ContactRequest.NameMaxLength + 1),
            new string('b', ContactRequest.NameMaxLength + 1),
            new string('c', 64) + "@" + new string('d', 63) + "." + new string('e', 63) + "." + new string('f', 57) + ".test",
            new string('g', ContactRequest.SubjectMaxLength + 1),
            new string('h', ContactRequest.MessageMaxLength + 1)));

        Assert.Equal(
            [
                ("FirstName", "Der Vorname darf höchstens 100 Zeichen lang sein."),
                ("LastName", "Der Nachname darf höchstens 100 Zeichen lang sein."),
                ("Email", "Die E-Mail-Adresse darf höchstens 254 Zeichen lang sein."),
                ("Subject", "Der Betreff darf höchstens 200 Zeichen lang sein."),
                ("Message", "Die Nachricht darf höchstens 5000 Zeichen lang sein."),
            ],
            result.Errors.Select(e => (e.Field, e.Message)));
        Assert.Empty(store.ContactRequests);
    }

    [Theory]
    [InlineData("Eri\nka", "Mustermann", "erika@example.test", "Frage", "FirstName")]
    [InlineData("Erika", "Muster\rmann", "erika@example.test", "Frage", "LastName")]
    [InlineData("Erika", "Mustermann", "erika@example.test\r\nBcc: x@example.test", "Frage", "Email")]
    [InlineData("Erika", "Mustermann", "erika@example.test", "Frage\nBcc: x@example.test", "Subject")]
    [InlineData("Erika", "Mustermann", "erika@example.test", "Frage\tzwei", "Subject")]
    [InlineData("Er\u0000ika", "Mustermann", "erika@example.test", "Frage", "FirstName")]
    public async Task Submit_RejectsLineBreaksAndControlCharactersInSingleLineFields(
        string firstName, string lastName, string email, string subject, string field)
    {
        var result = await Service().SubmitAsync(Valid(firstName, lastName, email, subject));

        Assert.Equal(field, Assert.Single(result.Errors).Field);
        Assert.Empty(store.ContactRequests);
    }

    [Fact]
    public async Task Submit_RejectsControlCharactersOtherThanLineBreaksAndTabsInTheMessage()
    {
        var result = await Service().SubmitAsync(Valid(message: "Hallo\u0007Welt"));

        Assert.Equal(("Message", "Die Nachricht enthält unzulässige Steuerzeichen."), (result.Errors[0].Field, result.Errors[0].Message));
        Assert.Empty(store.ContactRequests);
    }

    [Theory]
    [InlineData("erika")]
    [InlineData("erika@")]
    [InlineData("@example.test")]
    [InlineData("erika@example.test, max@example.test")]
    [InlineData("Erika <erika@example.test>")]
    [InlineData("erika@example.test.")]
    [InlineData("erika example@example.test")]
    public async Task Submit_RejectsAddressesTheMailDeliveryCouldNotUseAsReplyTo(string email)
    {
        var result = await Service().SubmitAsync(Valid(email: email));

        var error = Assert.Single(result.Errors);
        Assert.Equal(("Email", "Die E-Mail-Adresse ist ungültig."), (error.Field, error.Message));
        Assert.Empty(store.ContactRequests);
    }

    // ---- logs ----

    [Fact]
    public async Task TheLog_ContainsOnlyIds_NeverPersonalData()
    {
        var service = Service();
        var id = (await service.SubmitAsync(Valid())).ContactRequestId!.Value;
        await service.SubmitAsync(Valid(website: "spam"));
        await service.SubmitAsync(Valid(email: "kaputt"));
        await service.ListAsync(7, null, 1, 20);
        await service.GetAsync(7, id);
        await service.UpdateStatusAsync(7, id, ContactRequestStatus.Done);
        await service.DeleteAsync(7, id);

        foreach (var personal in new[] { "Erika", "Mustermann", "erika@example.test", "Kiosk", "geöffnet", "kaputt", "spam" })
        {
            Assert.DoesNotContain(personal, logs.AllText, StringComparison.OrdinalIgnoreCase);
        }

        Assert.Contains($"User 7 deleted contact request {id}", logs.AllText);
    }

    // ---- admin ----

    [Fact]
    public async Task UpdateStatus_RejectsAnUndefinedValue()
    {
        var service = Service();
        var id = (await service.SubmitAsync(Valid())).ContactRequestId!.Value;

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.UpdateStatusAsync(1, id, (ContactRequestStatus)42));

        Assert.Equal(ContactRequestStatus.New, Assert.Single(store.ContactRequests).Status);
    }

    [Theory]
    [InlineData("New", true, ContactRequestStatus.New)]
    [InlineData("InProgress", true, ContactRequestStatus.InProgress)]
    [InlineData("Done", true, ContactRequestStatus.Done)]
    [InlineData("done", false, default(ContactRequestStatus))]
    [InlineData("1", false, default(ContactRequestStatus))]
    [InlineData(" New", false, default(ContactRequestStatus))]
    [InlineData("", false, default(ContactRequestStatus))]
    [InlineData(null, false, default(ContactRequestStatus))]
    public void TryParseStatus_AcceptsOnlyTheExactNames(string? value, bool expected, ContactRequestStatus status)
    {
        Assert.Equal(expected, ContactRequestService.TryParseStatus(value, out var parsed));
        Assert.Equal(status, parsed);
    }
}
