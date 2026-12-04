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
    /// <summary>Returns the delivery state of all requests, optionally only those with <paramref name="status"/>.</summary>
    public Task<IReadOnlyList<ContactRequestEmail>> ListAsync(
        ContactRequestEmailStatus? status, CancellationToken cancellationToken = default) =>
        emails.ListAsync(status, cancellationToken);

    /// <summary>
    /// Sends the mail of one request (again), no matter whether it was sent or failed before. The recipient is the
    /// contact address valid when the mail goes out.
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

    /// <summary>Queues every failed mail again.</summary>
    /// <returns>The number of requeued mails.</returns>
    public async Task<int> RetryFailedAsync(int actingUserId, CancellationToken cancellationToken = default)
    {
        var ids = await emails.RequeueFailedAsync(Now, cancellationToken);
        if (ids.Count > 0)
        {
            deliverySignal.Notify();
        }

        logger.LogInformation(
            "User {ActorId} queued {Count} failed mail(s) again (contact requests {ContactRequestIds})",
            actingUserId, ids.Count, string.Join(", ", ids));
        return ids.Count;
    }

    private DateTime Now => timeProvider.GetUtcNow().UtcDateTime;
}
