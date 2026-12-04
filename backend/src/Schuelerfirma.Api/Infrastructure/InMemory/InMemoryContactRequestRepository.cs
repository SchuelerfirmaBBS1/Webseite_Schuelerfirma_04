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
