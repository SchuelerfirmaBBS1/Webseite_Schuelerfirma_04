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
            // Not touched: a pending mail that is due, because the delivery may be sending it right now.
            var reset = await ResetAsync(
                db.ContactRequestEmails.Where(e =>
                    e.ContactRequestId == contactRequestId && (e.Status != Pending || e.NextAttemptAt > now)),
                now,
                cancellationToken);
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

        Expression<Func<ContactRequestEmail, bool>> requeueable = lastError is null
            ? e => e.Status == failed || (e.Status == Pending && e.NextAttemptAt > now)
            : e => e.Status == failed && e.LastError == lastError;

        var candidates = await db.ContactRequestEmails
            .Where(requeueable)
            .OrderBy(e => e.ContactRequestId)
            .Select(e => e.ContactRequestId)
            .ToListAsync(cancellationToken);

        // One conditional update per mail, so only the mails this call really changed are reported: a mail that a
        // concurrent call (or "send again") requeued in between no longer matches and is not counted twice.
        var requeued = new List<int>(candidates.Count);
        foreach (var id in candidates)
        {
            if (await ResetAsync(db.ContactRequestEmails.Where(e => e.ContactRequestId == id).Where(requeueable), now, cancellationToken) > 0)
            {
                requeued.Add(id);
            }
        }

        return requeued;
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
