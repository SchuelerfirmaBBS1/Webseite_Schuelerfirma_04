using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;
using Schuelerfirma.Api.Application.Abstractions;
using Schuelerfirma.Api.Domain;

namespace Schuelerfirma.Api.Infrastructure.Persistence;

/// <summary>
/// EF Core / MySQL implementation of <see cref="IContactRequestEmailRepository"/>. Every state change is a single
/// conditional <c>UPDATE</c>, so it cannot overwrite a change made in between.
/// </summary>
public sealed class EfContactRequestEmailRepository(IDbContextFactory<SchuelerfirmaDbContext> contextFactory)
    : IContactRequestEmailRepository
{
    private const ContactRequestEmailStatus Pending = ContactRequestEmailStatus.Pending;

    /// <inheritdoc />
    public async Task<ContactRequestEmail?> GetAsync(int contactRequestId, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);

        return await db.ContactRequestEmails
            .AsNoTracking()
            .SingleOrDefaultAsync(e => e.ContactRequestId == contactRequestId, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ContactRequestEmail>> ListAsync(
        ContactRequestEmailStatus? status = null, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);

        var query = db.ContactRequestEmails.AsNoTracking();
        if (status is not null)
        {
            query = query.Where(e => e.Status == status);
        }

        return await query.OrderBy(e => e.ContactRequestId).ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ContactRequestEmail>> GetDueAsync(
        DateTime now, int maxCount, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);

        return await db.ContactRequestEmails
            .AsNoTracking()
            .Include(e => e.ContactRequest)
            .Where(e => e.Status == Pending && e.NextAttemptAt <= now)
            .OrderBy(e => e.NextAttemptAt)
            .ThenBy(e => e.ContactRequestId)
            .Take(maxCount)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public Task<bool> MarkSentAsync(int contactRequestId, DateTime sentAt, CancellationToken cancellationToken = default) =>
        UpdatePendingAsync(
            contactRequestId,
            setters => setters
                .SetProperty(e => e.Status, ContactRequestEmailStatus.Sent)
                .SetProperty(e => e.SentAt, sentAt)
                .SetProperty(e => e.LastError, (string?)null),
            cancellationToken);

    /// <inheritdoc />
    public Task<bool> RescheduleAsync(
        int contactRequestId,
        int attemptCount,
        DateTime nextAttemptAt,
        string lastError,
        CancellationToken cancellationToken = default) =>
        UpdatePendingAsync(
            contactRequestId,
            setters => setters
                .SetProperty(e => e.AttemptCount, attemptCount)
                .SetProperty(e => e.NextAttemptAt, nextAttemptAt)
                .SetProperty(e => e.LastError, lastError),
            cancellationToken);

    /// <inheritdoc />
    public Task<bool> MarkFailedAsync(
        int contactRequestId,
        int attemptCount,
        DateTime failedAt,
        string lastError,
        CancellationToken cancellationToken = default) =>
        UpdatePendingAsync(
            contactRequestId,
            setters => setters
                .SetProperty(e => e.Status, ContactRequestEmailStatus.Failed)
                .SetProperty(e => e.AttemptCount, attemptCount)
                .SetProperty(e => e.FailedAt, failedAt)
                .SetProperty(e => e.LastError, lastError),
            cancellationToken);

    /// <inheritdoc />
    public async Task<RequeueResult> RequeueAsync(int contactRequestId, DateTime now, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);

        // Two rounds: if the row is inserted by someone else between the checks, the second round sees it.
        for (var round = 0; round < 2; round++)
        {
            var reset = await ResetAsync(
                db.ContactRequestEmails.Where(e => e.ContactRequestId == contactRequestId && e.Status != Pending), now, cancellationToken);
            if (reset > 0)
            {
                return RequeueResult.Requeued;
            }

            if (await db.ContactRequestEmails.AnyAsync(e => e.ContactRequestId == contactRequestId, cancellationToken))
            {
                return RequeueResult.AlreadyPending;
            }

            if (!await db.ContactRequests.AnyAsync(r => r.ContactRequestId == contactRequestId, cancellationToken))
            {
                return RequeueResult.NotFound;
            }

            var entity = new ContactRequestEmail { ContactRequestId = contactRequestId, Status = Pending, NextAttemptAt = now };
            db.ContactRequestEmails.Add(entity);
            try
            {
                await db.SaveChangesAsync(cancellationToken);
                return RequeueResult.Requeued;
            }
            catch (DbUpdateException ex) when (MySqlExceptionTranslator.IsMissingReference(ex))
            {
                return RequeueResult.NotFound; // the request was deleted in between
            }
            catch (DbUpdateException ex) when (MySqlExceptionTranslator.IsDuplicateEntry(ex))
            {
                db.ChangeTracker.Clear();
            }
        }

        return RequeueResult.AlreadyPending;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<int>> RequeueFailedAsync(
        DateTime now, string? lastError = null, CancellationToken cancellationToken = default)
    {
        const ContactRequestEmailStatus failed = ContactRequestEmailStatus.Failed;
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);

        var query = db.ContactRequestEmails.Where(e => e.Status == failed);
        if (lastError is not null)
        {
            query = query.Where(e => e.LastError == lastError);
        }

        var ids = await query
            .OrderBy(e => e.ContactRequestId)
            .Select(e => e.ContactRequestId)
            .ToListAsync(cancellationToken);

        if (ids.Count > 0)
        {
            // Still conditional on the status: a mail requeued on its own in between is not touched again.
            await ResetAsync(
                db.ContactRequestEmails.Where(e => ids.Contains(e.ContactRequestId) && e.Status == failed), now, cancellationToken);
        }

        return ids;
    }

    private static Task<int> ResetAsync(IQueryable<ContactRequestEmail> query, DateTime now, CancellationToken cancellationToken) =>
        query.ExecuteUpdateAsync(
            setters => setters
                .SetProperty(e => e.Status, Pending)
                .SetProperty(e => e.AttemptCount, 0)
                .SetProperty(e => e.NextAttemptAt, now)
                .SetProperty(e => e.SentAt, (DateTime?)null)
                .SetProperty(e => e.FailedAt, (DateTime?)null)
                .SetProperty(e => e.LastError, (string?)null),
            cancellationToken);

    private async Task<bool> UpdatePendingAsync(
        int contactRequestId,
        Expression<Func<SetPropertyCalls<ContactRequestEmail>, SetPropertyCalls<ContactRequestEmail>>> setters,
        CancellationToken cancellationToken)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);

        var updated = await db.ContactRequestEmails
            .Where(e => e.ContactRequestId == contactRequestId && e.Status == Pending)
            .ExecuteUpdateAsync(setters, cancellationToken);
        return updated > 0;
    }
}
