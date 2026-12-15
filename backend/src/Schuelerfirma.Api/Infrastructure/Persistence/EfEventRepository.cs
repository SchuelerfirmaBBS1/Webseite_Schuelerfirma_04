using Microsoft.EntityFrameworkCore;
using Schuelerfirma.Api.Application.Abstractions;
using Schuelerfirma.Api.Application.Events;
using Schuelerfirma.Api.Domain;

namespace Schuelerfirma.Api.Infrastructure.Persistence;

/// <summary>
/// EF Core / MySQL implementation of <see cref="IEventRepository"/>. Upcoming and past are filtered and sorted in
/// SQL, comparing the stored local dates and times with "now" in Berlin.
/// </summary>
public sealed class EfEventRepository(IDbContextFactory<SchuelerfirmaDbContext> contextFactory) : IEventRepository
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<Event>> GetUpcomingAsync(LocalNow now, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var (today, time) = now;

        // Not ended: the last day is after today, or it is today and the end time (if any) is still ahead.
        return await Loaded(db)
            .Where(e => (e.EndDate ?? e.StartDate) > today
                || ((e.EndDate ?? e.StartDate) == today && (e.EndTime == null || e.EndTime > time)))
            // MySQL sorts NULL first in ascending order: all-day events before those with a time on the same day.
            .OrderBy(e => e.StartDate)
            .ThenBy(e => e.StartTime)
            .ThenBy(e => e.EventId)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Event>> GetPastAsync(LocalNow now, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var (today, time) = now;

        // Ended: the last day is before today, or it is today and the end time has passed.
        return await Loaded(db)
            .Where(e => (e.EndDate ?? e.StartDate) < today
                || ((e.EndDate ?? e.StartDate) == today && e.EndTime != null && e.EndTime <= time))
            // Exactly the reverse of the upcoming order (MySQL sorts NULL last in descending order).
            .OrderByDescending(e => e.StartDate)
            .ThenByDescending(e => e.StartTime)
            .ThenByDescending(e => e.EventId)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Event?> GetByIdAsync(int eventId, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);

        return await Loaded(db).SingleOrDefaultAsync(e => e.EventId == eventId, cancellationToken);
    }

    /// <inheritdoc />
    public async Task AddAsync(Event @event, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(@event);

        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);

        // Copy without navigations so EF does not try to insert images.
        var entity = new Event
        {
            Name = @event.Name,
            Description = @event.Description,
            Location = @event.Location,
            StartDate = @event.StartDate,
            StartTime = @event.StartTime,
            EndDate = @event.EndDate,
            EndTime = @event.EndTime,
        };
        db.Events.Add(entity);
        await db.SaveChangesAsync(cancellationToken);
        @event.EventId = entity.EventId;
    }

    /// <inheritdoc />
    public async Task<bool> UpdateAsync(Event @event, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(@event);

        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);

        var updated = await db.Events
            .Where(e => e.EventId == @event.EventId)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(e => e.Name, @event.Name)
                    .SetProperty(e => e.Description, @event.Description)
                    .SetProperty(e => e.Location, @event.Location)
                    .SetProperty(e => e.StartDate, @event.StartDate)
                    .SetProperty(e => e.StartTime, @event.StartTime)
                    .SetProperty(e => e.EndDate, @event.EndDate)
                    .SetProperty(e => e.EndTime, @event.EndTime),
                cancellationToken);
        return updated > 0;
    }

    /// <inheritdoc />
    public async Task<bool> DeleteAsync(int eventId, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        // Locked first, so an upload to this event either finished before (and its images are deleted below) or waits
        // and then finds no event (see EventRowLock).
        if (!await EventRowLock.TryLockAsync(db, eventId, cancellationToken))
        {
            await transaction.RollbackAsync(cancellationToken);
            return false;
        }

        // Images do not point to their owner, so the database would only remove the assignments: delete the images
        // first (their data and assignments go with them, ON DELETE CASCADE), then the event.
        await db.Images
            .Where(i => db.EventImages.Any(e => e.ImageId == i.ImageId && e.EventId == eventId))
            .ExecuteDeleteAsync(cancellationToken);
        await db.Events
            .Where(e => e.EventId == eventId)
            .ExecuteDeleteAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    private static IQueryable<Event> Loaded(SchuelerfirmaDbContext db) =>
        db.Events
            .AsNoTracking()
            .AsSplitQuery()
            .Include(e => e.Images.OrderBy(i => i.SortOrder).ThenBy(i => i.ImageId))
            .ThenInclude(i => i.Image);
}
