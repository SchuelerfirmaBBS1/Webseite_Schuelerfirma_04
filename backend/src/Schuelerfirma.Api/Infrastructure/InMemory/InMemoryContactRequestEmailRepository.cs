using Schuelerfirma.Api.Application.Abstractions;
using Schuelerfirma.Api.Domain;

namespace Schuelerfirma.Api.Infrastructure.InMemory;

/// <summary>In-memory <see cref="IContactRequestEmailRepository"/> for development and tests.</summary>
public sealed class InMemoryContactRequestEmailRepository(InMemoryStore store) : IContactRequestEmailRepository
{
    /// <inheritdoc />
    public Task<ContactRequestEmail?> GetAsync(int contactRequestId, CancellationToken cancellationToken = default)
    {
        lock (store.Sync)
        {
            return Task.FromResult(
                store.ContactRequestEmails.TryGetValue(contactRequestId, out var email) ? InMemoryStore.Copy(email) : null);
        }
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<ContactRequestEmail>> ListAsync(
        ContactRequestEmailStatus? status = null, CancellationToken cancellationToken = default)
    {
        lock (store.Sync)
        {
            IReadOnlyList<ContactRequestEmail> list =
            [
                .. store.ContactRequestEmails.Values
                    .Where(e => status is null || e.Status == status)
                    .OrderBy(e => e.ContactRequestId)
                    .Select(e => InMemoryStore.Copy(e)),
            ];
            return Task.FromResult(list);
        }
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<ContactRequestEmail>> GetDueAsync(
        DateTime now, int maxCount, CancellationToken cancellationToken = default)
    {
        lock (store.Sync)
        {
            IReadOnlyList<ContactRequestEmail> due =
            [
                .. store.ContactRequestEmails.Values
                    .Where(e => e.Status == ContactRequestEmailStatus.Pending && e.NextAttemptAt <= now)
                    .OrderBy(e => e.NextAttemptAt)
                    .ThenBy(e => e.ContactRequestId)
                    .Take(maxCount)
                    .Select(e => InMemoryStore.Copy(e, store.ContactRequests.Single(r => r.ContactRequestId == e.ContactRequestId))),
            ];
            return Task.FromResult(due);
        }
    }

    /// <inheritdoc />
    public Task<bool> MarkSentAsync(int contactRequestId, DateTime sentAt, CancellationToken cancellationToken = default) =>
        UpdatePending(contactRequestId, email =>
        {
            email.Status = ContactRequestEmailStatus.Sent;
            email.SentAt = sentAt;
            email.LastError = null;
        });

    /// <inheritdoc />
    public Task<bool> RescheduleAsync(
        int contactRequestId,
        int attemptCount,
        DateTime nextAttemptAt,
        string lastError,
        CancellationToken cancellationToken = default) =>
        UpdatePending(contactRequestId, email =>
        {
            email.AttemptCount = attemptCount;
            email.NextAttemptAt = nextAttemptAt;
            email.LastError = lastError;
        });

    /// <inheritdoc />
    public Task<bool> MarkFailedAsync(
        int contactRequestId,
        int attemptCount,
        DateTime failedAt,
        string lastError,
        CancellationToken cancellationToken = default) =>
        UpdatePending(contactRequestId, email =>
        {
            email.Status = ContactRequestEmailStatus.Failed;
            email.AttemptCount = attemptCount;
            email.FailedAt = failedAt;
            email.LastError = lastError;
        });

    /// <inheritdoc />
    public Task<RequeueResult> RequeueAsync(int contactRequestId, DateTime now, CancellationToken cancellationToken = default)
    {
        lock (store.Sync)
        {
            if (!store.ContactRequests.Exists(r => r.ContactRequestId == contactRequestId))
            {
                return Task.FromResult(RequeueResult.NotFound);
            }

            if (!store.ContactRequestEmails.TryGetValue(contactRequestId, out var email))
            {
                email = new ContactRequestEmail { ContactRequestId = contactRequestId };
                store.ContactRequestEmails[contactRequestId] = email;
            }
            else if (email.Status == ContactRequestEmailStatus.Pending && email.NextAttemptAt <= now)
            {
                return Task.FromResult(RequeueResult.AlreadyPending);
            }

            Reset(email, now);
            return Task.FromResult(RequeueResult.Requeued);
        }
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<int>> RequeueFailedAsync(
        DateTime now, string? lastError = null, CancellationToken cancellationToken = default)
    {
        lock (store.Sync)
        {
            var requeueable = store.ContactRequestEmails.Values
                .Where(e => lastError is null
                    ? e.Status == ContactRequestEmailStatus.Failed
                      || (e.Status == ContactRequestEmailStatus.Pending && e.NextAttemptAt > now)
                    : e.Status == ContactRequestEmailStatus.Failed && e.LastError == lastError)
                .OrderBy(e => e.ContactRequestId)
                .ToList();
            foreach (var email in requeueable)
            {
                Reset(email, now);
            }

            IReadOnlyList<int> ids = [.. requeueable.Select(e => e.ContactRequestId)];
            return Task.FromResult(ids);
        }
    }

    private static void Reset(ContactRequestEmail email, DateTime now)
    {
        email.Status = ContactRequestEmailStatus.Pending;
        email.AttemptCount = 0;
        email.NextAttemptAt = now;
        email.SentAt = null;
        email.FailedAt = null;
        email.LastError = null;
    }

    private Task<bool> UpdatePending(int contactRequestId, Action<ContactRequestEmail> change)
    {
        lock (store.Sync)
        {
            if (!store.ContactRequestEmails.TryGetValue(contactRequestId, out var email)
                || email.Status != ContactRequestEmailStatus.Pending)
            {
                return Task.FromResult(false);
            }

            change(email);
            return Task.FromResult(true);
        }
    }
}
