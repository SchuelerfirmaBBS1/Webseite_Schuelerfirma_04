using Schuelerfirma.Api.Application.Abstractions;
using Schuelerfirma.Api.Application.Email;
using Schuelerfirma.Api.Domain;

namespace Schuelerfirma.Api.Application.ContactRequests;

/// <summary>
/// Admin actions on the notification mails: see their delivery state and send them again, e.g. after the mail server
/// or the contact address was fixed, or when a mail got lost in the mailbox.
/// </summary>
public sealed class ContactRequestEmailService(
    IContactRequestEmailRepository emails,
    EmailDeliverySignal deliverySignal,
    TimeProvider timeProvider,
    ILogger<ContactRequestEmailService> logger)
{
    /// <summary>
    /// Stored as <see cref="ContactRequestEmail.LastError"/> when a mail failed because no contact address was set.
    /// Such mails are queued again as soon as an address is saved (<see cref="RequeueWaitingForContactEmailAsync"/>).
    /// </summary>
    public const string NoContactEmailError = "Keine Kontaktadresse eingestellt.";

    /// <summary>Returns the delivery state of all requests, optionally only those with <paramref name="status"/>.</summary>
    public Task<IReadOnlyList<ContactRequestEmail>> ListAsync(
        ContactRequestEmailStatus? status, CancellationToken cancellationToken = default) =>
        emails.ListAsync(status, cancellationToken);

    /// <summary>
    /// Sends the mail of one request (again), no matter whether it was sent or failed before; a mail that waits for its
    /// next attempt after a failure goes out now instead of later. The recipient is the contact address valid when the
    /// mail goes out.
    /// </summary>
    public async Task<RequeueResult> SendAgainAsync(int actingUserId, int contactRequestId, CancellationToken cancellationToken = default)
    {
        var result = await emails.RequeueAsync(contactRequestId, Now, cancellationToken);
        if (result == RequeueResult.Requeued)
        {
            deliverySignal.Notify();
            logger.LogInformation(
                "User {ActorId} queued the mail of contact request {ContactRequestId} again", actingUserId, contactRequestId);
        }

        return result;
    }

    /// <summary>
    /// Queues every failed mail again and sends the ones waiting for their next attempt now, e.g. after the mail server
    /// was down.
    /// </summary>
    /// <returns>The number of requeued mails.</returns>
    public async Task<int> RetryFailedAsync(int actingUserId, CancellationToken cancellationToken = default)
    {
        var ids = await emails.RequeueFailedAsync(Now, cancellationToken: cancellationToken);
        if (ids.Count > 0)
        {
            deliverySignal.Notify();
        }

        logger.LogInformation(
            "User {ActorId} queued {Count} failed or waiting mail(s) again (contact requests {ContactRequestIds})",
            actingUserId, ids.Count, string.Join(", ", ids));
        return ids.Count;
    }

    /// <summary>
    /// Queues again the mails that failed only because no contact address was set (<see cref="NoContactEmailError"/>).
    /// Called after the contact address was saved; mails that failed for other reasons stay failed.
    /// </summary>
    /// <returns>The number of requeued mails.</returns>
    public async Task<int> RequeueWaitingForContactEmailAsync(int actingUserId, CancellationToken cancellationToken = default)
    {
        var ids = await emails.RequeueFailedAsync(Now, NoContactEmailError, cancellationToken);
        if (ids.Count > 0)
        {
            deliverySignal.Notify();
            logger.LogInformation(
                "User {ActorId} set the contact e-mail address; {Count} mail(s) waiting for it were queued again (contact requests {ContactRequestIds})",
                actingUserId, ids.Count, string.Join(", ", ids));
        }

        return ids.Count;
    }

    private DateTime Now => timeProvider.GetUtcNow().UtcDateTime;
}
