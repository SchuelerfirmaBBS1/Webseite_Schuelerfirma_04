using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Schuelerfirma.Api.Application.ContactRequests;
using Schuelerfirma.Api.Application.Email;
using Schuelerfirma.Api.Domain;
using Schuelerfirma.Api.Infrastructure.InMemory;

namespace Schuelerfirma.Api.Tests.ContactRequests;

public class ContactRequestServiceTests
{
    private readonly FakeTimeProvider time = new(new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero));
    private readonly InMemoryStore store = new();
    private readonly EmailDeliverySignal signal = new();

    private ContactRequestService Service() =>
        new(new InMemoryContactRequestRepository(store), signal, time, NullLogger<ContactRequestService>.Instance);

    [Fact]
    public async Task Submit_StoresTheRequestAsNew_WithOnePendingMail_AndWakesTheDelivery()
    {
        var id = await Service().SubmitAsync(new ContactRequestInput("Erika", "Mustermann", "erika@example.test", "Frage", "Text"));

        var request = await new InMemoryContactRequestRepository(store).GetByIdAsync(id);
        var mails = await new InMemoryContactRequestEmailRepository(store).ListAsync();
        Assert.Equal(ContactRequestStatus.New, request!.Status);
        Assert.Equal(time.GetUtcNow().UtcDateTime, request.CreatedAt);
        var mail = Assert.Single(mails);
        Assert.Equal((id, ContactRequestEmailStatus.Pending), (mail.ContactRequestId, mail.Status));
        Assert.True(await signal.WaitAsync(TimeSpan.FromSeconds(5), TimeProvider.System, CancellationToken.None));
    }

    [Theory]
    [InlineData("Erika\n", "Mustermann", "erika@example.test", "Frage")]
    [InlineData("Erika", "Muster\rmann", "erika@example.test", "Frage")]
    [InlineData("Erika", "Mustermann", "erika@example.test\r\nBcc: x@example.test", "Frage")]
    [InlineData("Erika", "Mustermann", "erika@example.test", "Frage\nBcc: x@example.test")]
    public async Task Submit_RejectsLineBreaksInSingleLineFields(string firstName, string lastName, string email, string subject)
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            Service().SubmitAsync(new ContactRequestInput(firstName, lastName, email, subject, "Text")));

        Assert.Empty(store.ContactRequests);
    }

    [Fact]
    public async Task Submit_AllowsLineBreaksInTheMessage()
    {
        await Service().SubmitAsync(new ContactRequestInput("Erika", "Mustermann", "erika@example.test", "Frage", "Zeile 1\nZeile 2"));

        Assert.Single(store.ContactRequests);
    }

    [Fact]
    public async Task Submit_StoresTheAddressTrimmed()
    {
        var id = await Service().SubmitAsync(new ContactRequestInput("Erika", "Mustermann", "  erika@example.test ", "Frage", "Text"));

        Assert.Equal("erika@example.test", (await new InMemoryContactRequestRepository(store).GetByIdAsync(id))!.Email);
    }
}
