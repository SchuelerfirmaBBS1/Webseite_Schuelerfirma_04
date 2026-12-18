using Schuelerfirma.Api.Domain;

namespace Schuelerfirma.Api.Application.Abstractions;

/// <summary>Outcome of <see cref="IContactRequestEmailRepository.RequeueAsync"/>.</summary>
public enum RequeueResult
{
    /// <summary>The mail is pending again and due immediately.</summary>
    Requeued,

    /// <summary>There is no such contact request.</summary>
    NotFound,

    /// <summary>The mail is pending and already due, i.e. it goes out right now; nothing changed.</summary>
    AlreadyPending,
}

/// <summary>
/// The outbox of the contact request notifications (<see cref="ContactRequestEmail"/>). Returned entries are detached
/// copies. The state changes made by the delivery only apply while the mail is still
/// <see cref="ContactRequestEmailStatus.Pending"/>, so they never overwrite a newer decision.
/// </summary>
/// <remarks>EF Core: index over status and next attempt for <see cref="GetDueAsync"/>.</remarks>
public interface IContactRequestEmailRepository
{
    /// <summary>Returns the mail state of a request, without the request, or <c>null</c>.</summary>
    Task<ContactRequestEmail?> GetAsync(int contactRequestId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns all mail states (optionally only those with <paramref name="status"/>), without the requests, ordered
    /// by request id.
    /// </summary>
    Task<IReadOnlyList<ContactRequestEmail>> ListAsync(
        ContactRequestEmailStatus? status = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns up to <paramref name="maxCount"/> pending mails that are due at <paramref name="now"/>, oldest due first,
    /// with <see cref="ContactRequestEmail.ContactRequest"/> loaded.
    /// </summary>
    Task<IReadOnlyList<ContactRequestEmail>> GetDueAsync(
        DateTime now, int maxCount, CancellationToken cancellationToken = default);

    /// <summary>Marks a pending mail as sent.</summary>
    /// <returns><c>false</c> if the mail does not exist (any more) or is no longer pending.</returns>
    Task<bool> MarkSentAsync(int contactRequestId, DateTime sentAt, CancellationToken cancellationToken = default);

    /// <summary>Records a failed attempt of a pending mail; it stays pending and is due again at <paramref name="nextAttemptAt"/>.</summary>
    /// <returns><c>false</c> if the mail does not exist (any more) or is no longer pending.</returns>
    Task<bool> RescheduleAsync(
        int contactRequestId,
        int attemptCount,
        DateTime nextAttemptAt,
        string lastError,
        CancellationToken cancellationToken = default);

    /// <summary>Gives up a pending mail: it becomes <see cref="ContactRequestEmailStatus.Failed"/> and stays until requeued.</summary>
    /// <returns><c>false</c> if the mail does not exist (any more) or is no longer pending.</returns>
    Task<bool> MarkFailedAsync(
        int contactRequestId,
        int attemptCount,
        DateTime failedAt,
        string lastError,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Sends the mail of a request (again): a sent or failed mail, or a pending one that waits for its next attempt
    /// after a failure (<see cref="ContactRequestEmail.NextAttemptAt"/> after <paramref name="now"/>), becomes pending,
    /// due at <paramref name="now"/>, with no attempts and no error. A request without mail state gets one. A pending
    /// mail that is already due is left alone (<see cref="RequeueResult.AlreadyPending"/>).
    /// </summary>
    Task<RequeueResult> RequeueAsync(int contactRequestId, DateTime now, CancellationToken cancellationToken = default);

    /// <summary>
    /// Makes mails pending and due at <paramref name="now"/> again (no attempts, no error). Without
    /// <paramref name="lastError"/>: every failed mail and every pending mail that waits for its next attempt after a
    /// failure (<see cref="ContactRequestEmail.NextAttemptAt"/> after <paramref name="now"/>). With
    /// <paramref name="lastError"/>: only failed mails whose <see cref="ContactRequestEmail.LastError"/> is exactly that.
    /// </summary>
    /// <returns>
    /// The ids of the mails this call changed, in ascending order. A mail requeued by a concurrent call is counted only
    /// there.
    /// </returns>
    Task<IReadOnlyList<int>> RequeueFailedAsync(
        DateTime now, string? lastError = null, CancellationToken cancellationToken = default);
}
