using Schuelerfirma.Api.Application.Abstractions;
using Schuelerfirma.Api.Domain;

namespace Schuelerfirma.Api.Infrastructure.InMemory;

/// <summary>In-memory <see cref="IContactRequestRepository"/> for development and tests.</summary>
public sealed class InMemoryContactRequestRepository(InMemoryStore store) : IContactRequestRepository
{
    /// <inheritdoc />
    public Task AddAsync(ContactRequest request, DateTime now, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        lock (store.Sync)
        {
            var stored = InMemoryStore.Copy(request);
            stored.ContactRequestId = ++store.LastContactRequestId;
            store.ContactRequests.Add(stored);
            store.ContactRequestEmails[stored.ContactRequestId] = new ContactRequestEmail
            {
                ContactRequestId = stored.ContactRequestId,
                Status = ContactRequestEmailStatus.Pending,
                NextAttemptAt = now,
            };
            request.ContactRequestId = stored.ContactRequestId;
            return Task.CompletedTask;
        }
    }

    /// <inheritdoc />
    public Task<ContactRequest?> GetByIdAsync(int contactRequestId, CancellationToken cancellationToken = default)
    {
        lock (store.Sync)
        {
            var request = store.ContactRequests.Find(r => r.ContactRequestId == contactRequestId);
            return Task.FromResult(request is null ? null : InMemoryStore.Copy(request));
        }
    }

    /// <inheritdoc />
    public Task<ContactRequestPage> ListAsync(
        ContactRequestStatus? status, int skip, int take, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(skip);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(take);

        lock (store.Sync)
        {
            var matching = store.ContactRequests
                .Where(r => status is null || r.Status == status)
                .OrderByDescending(r => r.CreatedAt)
                .ThenByDescending(r => r.ContactRequestId)
                .ToList();
            IReadOnlyList<ContactRequest> items = [.. matching.Skip(skip).Take(take).Select(InMemoryStore.Copy)];
            return Task.FromResult(new ContactRequestPage(items, matching.Count));
        }
    }

    /// <inheritdoc />
    public Task<bool> UpdateStatusAsync(
        int contactRequestId, ContactRequestStatus status, CancellationToken cancellationToken = default)
    {
        lock (store.Sync)
        {
            var request = store.ContactRequests.Find(r => r.ContactRequestId == contactRequestId);
            if (request is null)
            {
                return Task.FromResult(false);
            }

            request.Status = status;
            return Task.FromResult(true);
        }
    }

    /// <inheritdoc />
    public Task<bool> DeleteAsync(int contactRequestId, CancellationToken cancellationToken = default)
    {
        lock (store.Sync)
        {
            store.ContactRequestEmails.Remove(contactRequestId);
            return Task.FromResult(store.ContactRequests.RemoveAll(r => r.ContactRequestId == contactRequestId) > 0);
        }
    }

    /// <inheritdoc />
    public Task<int> DeleteByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        lock (store.Sync)
        {
            var ids = store.ContactRequests
                .Where(r => InMemoryStore.SameText(r.Email, email))
                .Select(r => r.ContactRequestId)
                .ToList();
            foreach (var id in ids)
            {
                store.ContactRequestEmails.Remove(id);
            }

            store.ContactRequests.RemoveAll(r => ids.Contains(r.ContactRequestId));
            return Task.FromResult(ids.Count);
        }
    }
}
