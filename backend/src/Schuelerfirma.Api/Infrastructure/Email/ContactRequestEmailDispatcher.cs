using Microsoft.Extensions.Options;
using Schuelerfirma.Api.Application.Abstractions;
using Schuelerfirma.Api.Application.ContactRequests;
using Schuelerfirma.Api.Application.Email;
using Schuelerfirma.Api.Domain;

namespace Schuelerfirma.Api.Infrastructure.Email;

/// <summary>
/// Works through the outbox (<see cref="ContactRequestEmail"/>): sends due mails to the current contact address, retries
/// failures with growing waits and finally marks them as failed, where they wait for an admin to send them again.
/// Woken by <see cref="EmailDeliverySignal"/> and additionally every <see cref="EmailOutboxOptions.PollInterval"/>.
/// </summary>
/// <remarks>
/// Assumes a single instance of the API: two instances could send the same mail twice. Logs contain only the id of the
/// request, never names, addresses or text of the visitor.
/// </remarks>
public sealed class ContactRequestEmailDispatcher(
    IServiceScopeFactory scopes,
    IEmailSender sender,
    EmailDeliverySignal signal,
    TimeProvider timeProvider,
    IOptions<EmailOutboxOptions> options,
    ILogger<ContactRequestEmailDispatcher> logger) : BackgroundService
{
    /// <summary>Sends every mail that is due now, in rounds of <see cref="EmailOutboxOptions.BatchSize"/>.</summary>
    /// <returns>The number of mails handled (sent, rescheduled or failed).</returns>
    public async Task<int> DeliverDueAsync(CancellationToken cancellationToken = default)
    {
        var settings = options.Value;
        var total = 0;
        while (true)
        {
            var handled = await DeliverRoundAsync(settings, cancellationToken);
            total += handled;
            if (handled < settings.BatchSize)
            {
                return total;
            }
        }
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Right after the start: mails queued before a restart go out without waiting for a signal.
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await DeliverDueAsync(stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                // E.g. the database is unreachable; the next round tries again.
                logger.LogError(exception, "Delivering contact request mails failed");
            }

            try
            {
                await signal.WaitAsync(options.Value.PollInterval, timeProvider, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    private async Task<int> DeliverRoundAsync(EmailOutboxOptions settings, CancellationToken cancellationToken)
    {
        using var scope = scopes.CreateScope();
        var emails = scope.ServiceProvider.GetRequiredService<IContactRequestEmailRepository>();
        var applicationSettings = scope.ServiceProvider.GetRequiredService<IApplicationSettingsRepository>();
        var due = await emails.GetDueAsync(Now, settings.BatchSize, cancellationToken);

        foreach (var email in due)
        {
            await DeliverAsync(emails, applicationSettings, email, settings, cancellationToken);
        }

        return due.Count;
    }

    private async Task DeliverAsync(
        IContactRequestEmailRepository emails,
        IApplicationSettingsRepository applicationSettings,
        ContactRequestEmail email,
        EmailOutboxOptions settings,
        CancellationToken cancellationToken)
    {
        var id = email.ContactRequestId;

        // Read for every mail, not once per round: the recipient is the address valid when this mail goes out, even if
        // an admin changes it while a long round (e.g. with a slow mail server) is running.
        var contactEmail = (await applicationSettings.GetAsync(cancellationToken)).ContactEmail;
        if (string.IsNullOrWhiteSpace(contactEmail))
        {
            // Nothing to retry until an admin sets the address; saving it queues these mails again.
            await emails.MarkFailedAsync(id, email.AttemptCount, Now, ContactRequestEmailService.NoContactEmailError, cancellationToken);
            logger.LogWarning(
                "Mail of contact request {ContactRequestId} not sent: no contact e-mail address is set in the settings", id);
            await RequeueIfContactEmailWasSetAsync(emails, applicationSettings, cancellationToken);
            return;
        }

        var attempts = email.AttemptCount + 1;
        try
        {
            var message = ContactRequestEmailComposer.Compose(email.ContactRequest!, contactEmail);
            await sender.SendAsync(message, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            var error = Describe(exception);

            // A message the server can never accept (invalid address, line break) does not get better by waiting.
            if (attempts >= settings.MaxAttempts || exception is ArgumentException)
            {
                await emails.MarkFailedAsync(id, attempts, Now, error, cancellationToken);
                logger.LogError(
                    exception, "Mail of contact request {ContactRequestId} failed after {Attempts} attempt(s); it waits for an admin",
                    id, attempts);
                return;
            }

            var next = Now + RetryDelay(settings.RetryDelay, attempts);
            await emails.RescheduleAsync(id, attempts, next, error, cancellationToken);
            logger.LogWarning(
                exception, "Mail of contact request {ContactRequestId} not sent (attempt {Attempts}); next attempt at {NextAttemptAt:u}",
                id, attempts, next);
            return;
        }

        // The mail is out: record it even if the application is shutting down right now, otherwise it would be sent
        // again after the restart. If the database fails here, the mail goes out twice (at-least-once delivery).
        if (await emails.MarkSentAsync(id, Now, CancellationToken.None))
        {
            logger.LogInformation("Mail of contact request {ContactRequestId} sent", id);
        }
    }

    /// <summary>
    /// Closes the gap between reading the address and marking the mail failed: saving the first address queues only
    /// mails that are already failed, so a mail this round marked failed just after the save would wait forever. Saving
    /// happens before its requeue, and the requeue either sees the mail failed or ran before this check, which then sees
    /// the address.
    /// </summary>
    private async Task RequeueIfContactEmailWasSetAsync(
        IContactRequestEmailRepository emails,
        IApplicationSettingsRepository applicationSettings,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace((await applicationSettings.GetAsync(cancellationToken)).ContactEmail))
        {
            return;
        }

        var ids = await emails.RequeueFailedAsync(Now, ContactRequestEmailService.NoContactEmailError, cancellationToken);
        if (ids.Count > 0)
        {
            signal.Notify();
            logger.LogInformation(
                "A contact e-mail address was set meanwhile; {Count} mail(s) queued again (contact requests {ContactRequestIds})",
                ids.Count, string.Join(", ", ids));
        }
    }

    /// <summary>Wait after the <paramref name="attempts"/>-th failure: the base delay, then four times as long each time.</summary>
    internal static TimeSpan RetryDelay(TimeSpan baseDelay, int attempts) =>
        baseDelay * Math.Pow(4, Math.Min(attempts - 1, 10));

    /// <summary>Single line of at most <see cref="ContactRequestEmail.LastErrorMaxLength"/> characters for the admin panel.</summary>
    internal static string Describe(Exception exception)
    {
        var text = $"{exception.GetType().Name}: {exception.Message}";
        text = string.Create(text.Length, text, static (span, source) =>
        {
            for (var i = 0; i < span.Length; i++)
            {
                span[i] = char.IsControl(source[i]) ? ' ' : source[i];
            }
        });
        return text.Length <= ContactRequestEmail.LastErrorMaxLength
            ? text
            : text[..(ContactRequestEmail.LastErrorMaxLength - 1)] + "…";
    }

    private DateTime Now => timeProvider.GetUtcNow().UtcDateTime;
}
