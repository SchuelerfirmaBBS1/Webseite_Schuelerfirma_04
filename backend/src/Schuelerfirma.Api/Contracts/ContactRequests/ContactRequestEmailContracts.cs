using Schuelerfirma.Api.Domain;

namespace Schuelerfirma.Api.Contracts.ContactRequests;

/// <summary>Delivery state of the notification mail of one contact request. Contains no personal data.</summary>
/// <param name="ContactRequestId">Id of the contact request.</param>
/// <param name="Status"><c>Pending</c>, <c>Sent</c> or <c>Failed</c>.</param>
/// <param name="AttemptCount">Failed attempts since the mail was (re)queued.</param>
/// <param name="NextAttemptAt">Next attempt (UTC) while pending.</param>
/// <param name="SentAt">When the mail was sent (UTC), or <c>null</c>.</param>
/// <param name="FailedAt">When the delivery was given up (UTC), or <c>null</c>.</param>
/// <param name="LastError">Short description of the last error, or <c>null</c>.</param>
public sealed record ContactRequestEmailResponse(
    int ContactRequestId,
    string Status,
    int AttemptCount,
    DateTime? NextAttemptAt,
    DateTime? SentAt,
    DateTime? FailedAt,
    string? LastError)
{
    /// <summary>Maps a stored mail state.</summary>
    public static ContactRequestEmailResponse From(ContactRequestEmail email) => new(
        email.ContactRequestId,
        email.Status.ToString(),
        email.AttemptCount,
        email.Status == ContactRequestEmailStatus.Pending ? email.NextAttemptAt : null,
        email.SentAt,
        email.FailedAt,
        email.LastError);
}

/// <summary>Answer of <c>POST /api/admin/contact-request-emails/retry-failed</c>.</summary>
/// <param name="Requeued">Number of failed or waiting mails that this call made due now.</param>
public sealed record RetryFailedEmailsResponse(int Requeued);
