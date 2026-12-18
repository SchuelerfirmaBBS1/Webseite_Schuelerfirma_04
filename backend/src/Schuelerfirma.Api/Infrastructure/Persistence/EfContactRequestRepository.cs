using Microsoft.EntityFrameworkCore;
using Schuelerfirma.Api.Application.Abstractions;
using Schuelerfirma.Api.Domain;

namespace Schuelerfirma.Api.Infrastructure.Persistence;

/// <summary>
/// EF Core / MySQL implementation of <see cref="IContactRequestRepository"/>. A request and its notification mail are
/// written in one transaction.
/// </summary>
public sealed class EfContactRequestRepository(IDbContextFactory<SchuelerfirmaDbContext> contextFactory) : IContactRequestRepository
{
    /// <inheritdoc />
    public async Task AddAsync(ContactRequest request, DateTime now, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);

        var entity = new ContactRequest
        {
            FirstName = request.FirstName,
            LastName = request.LastName,
            Email = request.Email,
            Subject = request.Subject,
            Message = request.Message,
            CreatedAt = request.CreatedAt,
            Status = request.Status,
        };

        // One SaveChanges inserts both rows in one transaction; the navigation gives the mail the generated id.
        db.ContactRequestEmails.Add(new ContactRequestEmail
        {
            ContactRequest = entity,
            Status = ContactRequestEmailStatus.Pending,
            NextAttemptAt = now,
        });
        await db.SaveChangesAsync(cancellationToken);

        request.ContactRequestId = entity.ContactRequestId;
    }

    /// <inheritdoc />
    public async Task<ContactRequest?> GetByIdAsync(int contactRequestId, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);

        return await db.ContactRequests
            .AsNoTracking()
            .SingleOrDefaultAsync(r => r.ContactRequestId == contactRequestId, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ContactRequestPage> ListAsync(
        ContactRequestStatus? status, int skip, int take, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(skip);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(take);

        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);

        var query = db.ContactRequests.AsNoTracking();
        if (status is not null)
        {
            query = query.Where(r => r.Status == status);
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(r => r.CreatedAt)
            .ThenByDescending(r => r.ContactRequestId)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
        return new ContactRequestPage(items, total);
    }

    /// <inheritdoc />
    public async Task<bool> UpdateStatusAsync(
        int contactRequestId, ContactRequestStatus status, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);

        // Pomelo reports matched rows, so setting the current status again still counts as found.
        return await db.ContactRequests
            .Where(r => r.ContactRequestId == contactRequestId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(r => r.Status, status), cancellationToken) > 0;
    }

    /// <inheritdoc />
    public async Task<bool> DeleteAsync(int contactRequestId, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);

        // The foreign key removes the mail state.
        return await db.ContactRequests
            .Where(r => r.ContactRequestId == contactRequestId)
            .ExecuteDeleteAsync(cancellationToken) > 0;
    }

    /// <inheritdoc />
    public async Task<int> DeleteByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(email);

        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);

        // The column's collation compares case-insensitively; the foreign key removes the mail states.
        return await db.ContactRequests
            .Where(r => r.Email == email)
            .ExecuteDeleteAsync(cancellationToken);
    }
}
