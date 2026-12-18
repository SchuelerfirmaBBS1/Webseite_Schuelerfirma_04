using System.Net.Sockets;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Schuelerfirma.Api.Application.Abstractions;
using Schuelerfirma.Api.Application.ContactRequests;
using Schuelerfirma.Api.Application.Email;
using Schuelerfirma.Api.Domain;
using Schuelerfirma.Api.Infrastructure.Email;
using Schuelerfirma.Api.Infrastructure.InMemory;
using Schuelerfirma.Api.Tests.Auth;

namespace Schuelerfirma.Api.Tests.ContactRequests;

public sealed class ContactRequestEmailDispatcherTests : IDisposable
{
    private const string ContactEmail = "info@schuelerfirma.example";
    private const string VisitorEmail = "erika@example.test";

    private readonly FakeTimeProvider time = new(new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero));
    private readonly CollectingEmailSender sender = new();
    private readonly ListLoggerProvider logs = new();
    private readonly EmailOutboxOptions options = new() { RetryDelay = TimeSpan.FromMinutes(1), MaxAttempts = 3, BatchSize = 2 };
    private readonly ServiceProvider services;
    private readonly ContactRequestEmailDispatcher dispatcher;
    private readonly ContactRequestService contactRequests;

    public ContactRequestEmailDispatcherTests()
    {
        services = new ServiceCollection()
            .AddLogging(logging => logging.AddProvider(logs).SetMinimumLevel(LogLevel.Trace))
            .AddInMemoryPersistence()
            .BuildServiceProvider();
        var signal = new EmailDeliverySignal();
        dispatcher = new ContactRequestEmailDispatcher(
            services.GetRequiredService<IServiceScopeFactory>(),
            sender,
            signal,
            time,
            Options.Create(options),
            services.GetRequiredService<ILogger<ContactRequestEmailDispatcher>>());
        contactRequests = new ContactRequestService(
            services.GetRequiredService<IContactRequestRepository>(),
            new MailAddressRules(),
            signal,
            time,
            services.GetRequiredService<ILogger<ContactRequestService>>());
    }

    public void Dispose() => services.Dispose();

    private IContactRequestEmailRepository Emails => services.GetRequiredService<IContactRequestEmailRepository>();

    private Task SetContactEmailAsync(string? address) =>
        services.GetRequiredService<IApplicationSettingsRepository>().SaveAsync(new ApplicationSettings { ContactEmail = address });

    private async Task<int> SubmitAsync(string email = VisitorEmail) =>
        (await contactRequests.SubmitAsync(
            new ContactRequestInput("Erika", "Mustermann", email, "Frage zum Kiosk", "Habt ihr morgen geöffnet?"))).ContactRequestId!.Value;

    [Fact]
    public async Task ANewRequest_SendsExactlyOneMail_ToTheContactAddress_WithTheVisitorOnlyAsReplyTo()
    {
        await SetContactEmailAsync(ContactEmail);
        var id = await SubmitAsync();

        Assert.Empty(sender.Sent); // submitting never waits for the mail server
        await dispatcher.DeliverDueAsync();
        await dispatcher.DeliverDueAsync();

        var mail = Assert.Single(sender.Sent);
        Assert.Equal(ContactEmail, mail.To);
        Assert.Equal(VisitorEmail, mail.ReplyTo);
        Assert.Equal("Kontaktanfrage: Frage zum Kiosk", mail.Subject);
        Assert.Contains("Habt ihr morgen geöffnet?", mail.Body);
        var state = await Emails.GetAsync(id);
        Assert.Equal(ContactRequestEmailStatus.Sent, state!.Status);
        Assert.Equal(time.GetUtcNow().UtcDateTime, state.SentAt);
    }

    [Fact]
    public async Task UnreachableMailServer_RetriesLater_AndLogsTheError()
    {
        await SetContactEmailAsync(ContactEmail);
        var id = await SubmitAsync();
        sender.Failure = new SocketException((int)SocketError.ConnectionRefused);

        await dispatcher.DeliverDueAsync();

        var state = await Emails.GetAsync(id);
        Assert.Equal(ContactRequestEmailStatus.Pending, state!.Status);
        Assert.Equal(1, state.AttemptCount);
        Assert.Equal(time.GetUtcNow().UtcDateTime.AddMinutes(1), state.NextAttemptAt);
        Assert.StartsWith("SocketException:", state.LastError);
        Assert.Contains(logs.Entries, e => e.Level == LogLevel.Warning && e.Message.Contains($"contact request {id}"));

        // Not due yet: nothing happens.
        await dispatcher.DeliverDueAsync();
        Assert.Equal(1, sender.Calls);

        // The server is back: the retry sends the mail.
        sender.Failure = null;
        time.Advance(TimeSpan.FromMinutes(1));
        await dispatcher.DeliverDueAsync();

        Assert.Single(sender.Sent);
        Assert.Equal(ContactRequestEmailStatus.Sent, (await Emails.GetAsync(id))!.Status);
    }

    [Fact]
    public async Task AfterMaxAttempts_TheMailIsKeptAsFailed_WithItsError()
    {
        await SetContactEmailAsync(ContactEmail);
        var id = await SubmitAsync();
        sender.Failure = new TimeoutException("Der Mailserver antwortet nicht.");

        await dispatcher.DeliverDueAsync(); // attempt 1, next after 1 min
        time.Advance(TimeSpan.FromMinutes(1));
        await dispatcher.DeliverDueAsync(); // attempt 2, next after 4 min
        time.Advance(TimeSpan.FromMinutes(4));
        await dispatcher.DeliverDueAsync(); // attempt 3 = MaxAttempts
        time.Advance(TimeSpan.FromDays(1));
        await dispatcher.DeliverDueAsync(); // nothing left to do

        var state = await Emails.GetAsync(id);
        Assert.Equal(3, sender.Calls);
        Assert.Equal(ContactRequestEmailStatus.Failed, state!.Status);
        Assert.Equal(3, state.AttemptCount);
        Assert.Equal("TimeoutException: Der Mailserver antwortet nicht.", state.LastError);
        Assert.NotNull(state.FailedAt);
        Assert.Contains(logs.Entries, e => e.Level == LogLevel.Error && e.Message.Contains($"contact request {id} failed after 3"));
    }

    [Fact]
    public async Task WithoutContactAddress_NoMailIsSent_TheMailWaitsAsFailed_AndAWarningIsLogged()
    {
        var id = await SubmitAsync();

        await dispatcher.DeliverDueAsync();

        var state = await Emails.GetAsync(id);
        Assert.Equal(0, sender.Calls);
        Assert.Equal(ContactRequestEmailStatus.Failed, state!.Status);
        Assert.Equal(ContactRequestEmailService.NoContactEmailError, state.LastError);
        Assert.Contains(logs.Entries, e => e.Level == LogLevel.Warning && e.Message.Contains("no contact e-mail address"));
    }

    [Fact]
    public async Task ARequeuedMail_GoesToTheContactAddressValidWhenItIsSent()
    {
        await SetContactEmailAsync("alt@schuelerfirma.example");
        var id = await SubmitAsync();
        sender.Failure = new InvalidOperationException("550 Mailbox unavailable");
        options.MaxAttempts = 1;
        await dispatcher.DeliverDueAsync();
        Assert.Equal(ContactRequestEmailStatus.Failed, (await Emails.GetAsync(id))!.Status);

        // The admin fixes the address and sends the failed mails again.
        sender.Failure = null;
        await SetContactEmailAsync(ContactEmail);
        await Emails.RequeueFailedAsync(time.GetUtcNow().UtcDateTime);
        await dispatcher.DeliverDueAsync();

        Assert.Equal(ContactEmail, Assert.Single(sender.Sent).To);
    }

    [Fact]
    public async Task AMailWithAnInvalidRecipient_FailsAtOnce_WithoutWaitingForRetries()
    {
        await SetContactEmailAsync(ContactEmail);
        var id = await SubmitAsync();
        sender.Failure = new ArgumentException("Not a plain e-mail address.");

        await dispatcher.DeliverDueAsync();

        var state = await Emails.GetAsync(id);
        Assert.Equal(ContactRequestEmailStatus.Failed, state!.Status);
        Assert.Equal(1, state.AttemptCount);
    }

    [Fact]
    public async Task DeliverDue_WorksThroughMoreMailsThanOneBatch()
    {
        await SetContactEmailAsync(ContactEmail);
        for (var i = 0; i < 5; i++)
        {
            await SubmitAsync($"besucher{i}@example.test");
        }

        var handled = await dispatcher.DeliverDueAsync();

        Assert.Equal(5, handled);
        Assert.Equal(5, sender.Sent.Count);
    }

    [Fact]
    public async Task Logs_ContainOnlyTheRequestId_NoPersonalData()
    {
        await SetContactEmailAsync(ContactEmail);
        await SubmitAsync();
        sender.Failure = new TimeoutException("timeout");
        await dispatcher.DeliverDueAsync();
        sender.Failure = null;
        time.Advance(TimeSpan.FromHours(1));
        await dispatcher.DeliverDueAsync();

        Assert.DoesNotContain(VisitorEmail, logs.AllText);
        Assert.DoesNotContain("Mustermann", logs.AllText);
        Assert.DoesNotContain("Kiosk", logs.AllText);
    }

    [Fact]
    public async Task AShutdownRightAfterSending_StillRecordsTheMailAsSent_SoItIsNotSentAgain()
    {
        // Like the real database, this repository gives up when the token is cancelled.
        var store = new InMemoryStore();
        using var provider = new ServiceCollection()
            .AddLogging()
            .AddSingleton(store)
            .AddSingleton<IContactRequestEmailRepository>(new TokenHonouringEmails(new InMemoryContactRequestEmailRepository(store)))
            .AddInMemoryPersistence()
            .BuildServiceProvider();
        await provider.GetRequiredService<IApplicationSettingsRepository>()
            .SaveAsync(new ApplicationSettings { ContactEmail = ContactEmail });
        using var shutdown = new CancellationTokenSource();
        var mailServer = new CollectingEmailSender { AfterSend = shutdown.Cancel };
        var signal = new EmailDeliverySignal();
        var localDispatcher = new ContactRequestEmailDispatcher(
            provider.GetRequiredService<IServiceScopeFactory>(), mailServer, signal, time, Options.Create(options),
            provider.GetRequiredService<ILogger<ContactRequestEmailDispatcher>>());
        var id = (await new ContactRequestService(
                provider.GetRequiredService<IContactRequestRepository>(), new MailAddressRules(), signal, time,
                provider.GetRequiredService<ILogger<ContactRequestService>>())
            .SubmitAsync(new ContactRequestInput("Erika", "Mustermann", VisitorEmail, "Frage", "Text"))).ContactRequestId!.Value;

        await localDispatcher.DeliverDueAsync(shutdown.Token); // the application stops right after the mail went out
        await localDispatcher.DeliverDueAsync();               // after the restart

        Assert.Equal(1, mailServer.Calls);
        Assert.Equal(ContactRequestEmailStatus.Sent, (await provider.GetRequiredService<IContactRequestEmailRepository>().GetAsync(id))!.Status);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(2, 4)]
    [InlineData(3, 16)]
    [InlineData(5, 256)]
    public void RetryDelay_GrowsFourfold(int attempts, int minutes) =>
        Assert.Equal(TimeSpan.FromMinutes(minutes), ContactRequestEmailDispatcher.RetryDelay(TimeSpan.FromMinutes(1), attempts));

    [Fact]
    public void Describe_IsASingleShortLine()
    {
        var text = ContactRequestEmailDispatcher.Describe(new InvalidOperationException("Zeile 1\r\nZeile 2" + new string('x', 600)));

        Assert.DoesNotContain('\n', text);
        Assert.DoesNotContain('\r', text);
        Assert.Equal(ContactRequestEmail.LastErrorMaxLength, text.Length);
        Assert.StartsWith("InvalidOperationException: Zeile 1  Zeile 2", text);
    }

    /// <summary>Settings that run a callback after every read, to let an "admin" act while a round is running.</summary>
    private sealed class ObservedSettings(IApplicationSettingsRepository inner, Func<int, Task> afterRead) : IApplicationSettingsRepository
    {
        private int reads;

        public async Task<ApplicationSettings> GetAsync(CancellationToken cancellationToken = default)
        {
            var settings = await inner.GetAsync(cancellationToken);
            await afterRead(Interlocked.Increment(ref reads));
            return settings; // the value as it was read, even if the callback changed the stored one
        }

        public Task SaveAsync(ApplicationSettings settings, CancellationToken cancellationToken = default) =>
            inner.SaveAsync(settings, cancellationToken);
    }

    /// <summary>A dispatcher over its own store whose settings reads are observed by <paramref name="afterRead"/>.</summary>
    private (ServiceProvider Provider, ContactRequestEmailDispatcher Dispatcher, ContactRequestService Requests, EmailDeliverySignal Signal)
        CreateObserved(Func<IServiceProvider, int, Task> afterRead)
    {
        IServiceProvider? root = null;
        var provider = new ServiceCollection()
            .AddLogging(logging => logging.AddProvider(logs).SetMinimumLevel(LogLevel.Trace))
            .AddSingleton<InMemoryStore>()
            .AddSingleton<IApplicationSettingsRepository>(sp => new ObservedSettings(
                new InMemoryApplicationSettingsRepository(sp.GetRequiredService<InMemoryStore>()),
                reads => afterRead(root!, reads)))
            .AddInMemoryPersistence()
            .BuildServiceProvider();
        root = provider;
        var signal = new EmailDeliverySignal();
        var observedDispatcher = new ContactRequestEmailDispatcher(
            provider.GetRequiredService<IServiceScopeFactory>(), sender, signal, time, Options.Create(options),
            provider.GetRequiredService<ILogger<ContactRequestEmailDispatcher>>());
        var requests = new ContactRequestService(
            provider.GetRequiredService<IContactRequestRepository>(), new MailAddressRules(), signal, time,
            provider.GetRequiredService<ILogger<ContactRequestService>>());
        return (provider, observedDispatcher, requests, signal);
    }

    private static async Task<int> SubmitWithAsync(ContactRequestService requests, string email = VisitorEmail) =>
        (await requests.SubmitAsync(new ContactRequestInput("Erika", "Mustermann", email, "Frage", "Text"))).ContactRequestId!.Value;

    [Fact]
    public async Task AFirstContactAddressSavedWhileARoundRuns_StillReachesTheMailTheRoundMarksFailed()
    {
        var adminActed = false;
        var (provider, observed, requests, signal) = CreateObserved(async (root, reads) =>
        {
            if (reads != 1)
            {
                return;
            }

            // Right after the delivery read "no address": the admin saves one, and saving queues the waiting mails.
            // The mail is still pending, so this finds nothing.
            await root.GetRequiredService<IApplicationSettingsRepository>()
                .SaveAsync(new ApplicationSettings { ContactEmail = ContactEmail });
            var requeuedBySaving = await root.GetRequiredService<IContactRequestEmailRepository>()
                .RequeueFailedAsync(time.GetUtcNow().UtcDateTime, ContactRequestEmailService.NoContactEmailError);
            Assert.Empty(requeuedBySaving);
            adminActed = true;
        });
        using var _ = provider;
        var id = await SubmitWithAsync(requests);
        // Consume the signal of the submission (returns at once when one is there).
        Assert.True(await signal.WaitAsync(TimeSpan.FromSeconds(5), TimeProvider.System, CancellationToken.None));

        await observed.DeliverDueAsync();

        Assert.True(adminActed);
        var emails = provider.GetRequiredService<IContactRequestEmailRepository>();
        Assert.Equal(ContactRequestEmailStatus.Pending, (await emails.GetAsync(id))!.Status);
        // The dispatcher woke itself, so the next round starts at once.
        Assert.True(await signal.WaitAsync(TimeSpan.FromSeconds(5), TimeProvider.System, CancellationToken.None));
        Assert.Contains("A contact e-mail address was set meanwhile", logs.AllText);

        await observed.DeliverDueAsync();

        Assert.Equal(ContactRequestEmailStatus.Sent, (await emails.GetAsync(id))!.Status);
        Assert.Equal(ContactEmail, Assert.Single(sender.Sent).To);
    }

    [Fact]
    public async Task AnAddressChangedDuringARound_IsUsedForTheRemainingMailsOfThatRound()
    {
        var (provider, observed, requests, _) = CreateObserved(async (root, reads) =>
        {
            if (reads == 1)
            {
                await root.GetRequiredService<IApplicationSettingsRepository>()
                    .SaveAsync(new ApplicationSettings { ContactEmail = "neu@schuelerfirma.example" });
            }
        });
        using var _ = provider;
        await provider.GetRequiredService<IApplicationSettingsRepository>()
            .SaveAsync(new ApplicationSettings { ContactEmail = "alt@schuelerfirma.example" });
        await SubmitWithAsync(requests, "a@example.test");
        await SubmitWithAsync(requests, "b@example.test");

        await observed.DeliverDueAsync();

        Assert.Equal(["alt@schuelerfirma.example", "neu@schuelerfirma.example"], sender.Sent.Select(m => m.To));
    }
}

/// <summary>Passes everything through, but like a database refuses to record "sent" once the token is cancelled.</summary>
internal sealed class TokenHonouringEmails(IContactRequestEmailRepository inner) : IContactRequestEmailRepository
{
    public Task<ContactRequestEmail?> GetAsync(int contactRequestId, CancellationToken cancellationToken = default) =>
        inner.GetAsync(contactRequestId, cancellationToken);

    public Task<IReadOnlyList<ContactRequestEmail>> ListAsync(
        ContactRequestEmailStatus? status = null, CancellationToken cancellationToken = default) =>
        inner.ListAsync(status, cancellationToken);

    public Task<IReadOnlyList<ContactRequestEmail>> GetDueAsync(DateTime now, int maxCount, CancellationToken cancellationToken = default) =>
        inner.GetDueAsync(now, maxCount, cancellationToken);

    public Task<bool> MarkSentAsync(int contactRequestId, DateTime sentAt, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return inner.MarkSentAsync(contactRequestId, sentAt, cancellationToken);
    }

    public Task<bool> RescheduleAsync(
        int contactRequestId, int attemptCount, DateTime nextAttemptAt, string lastError, CancellationToken cancellationToken = default) =>
        inner.RescheduleAsync(contactRequestId, attemptCount, nextAttemptAt, lastError, cancellationToken);

    public Task<bool> MarkFailedAsync(
        int contactRequestId, int attemptCount, DateTime failedAt, string lastError, CancellationToken cancellationToken = default) =>
        inner.MarkFailedAsync(contactRequestId, attemptCount, failedAt, lastError, cancellationToken);

    public Task<RequeueResult> RequeueAsync(int contactRequestId, DateTime now, CancellationToken cancellationToken = default) =>
        inner.RequeueAsync(contactRequestId, now, cancellationToken);

    public Task<IReadOnlyList<int>> RequeueFailedAsync(
        DateTime now, string? lastError = null, CancellationToken cancellationToken = default) =>
        inner.RequeueFailedAsync(now, lastError, cancellationToken);
}
