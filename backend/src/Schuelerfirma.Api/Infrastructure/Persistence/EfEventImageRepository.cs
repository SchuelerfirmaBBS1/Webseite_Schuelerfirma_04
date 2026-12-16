using Microsoft.EntityFrameworkCore;
using Schuelerfirma.Api.Application.Abstractions;
using Schuelerfirma.Api.Application.Images;
using Schuelerfirma.Api.Domain;

namespace Schuelerfirma.Api.Infrastructure.Persistence;

/// <summary>
/// EF Core / MySQL implementation of <see cref="IEventImageRepository"/>. All images of an upload (records, data and
/// assignments) are written in one transaction while the event is locked (<see cref="EventRowLock"/>); changing an
/// image takes the same lock, so the event keeps at most one main image.
/// </summary>
public sealed class EfEventImageRepository(IDbContextFactory<SchuelerfirmaDbContext> contextFactory) : IEventImageRepository
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<EventImage>> AddAsync(
        int eventId, IReadOnlyList<NewImage> images, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(images);
        if (images.Count == 0)
        {
            return [];
        }

        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        if (!await EventRowLock.TryLockAsync(db, eventId, cancellationToken))
        {
            throw new ReferencedEntityNotFoundException(nameof(Event));
        }

        // Read under the lock, so a parallel upload cannot take the same positions or also claim the main image.
        var existing = db.EventImages.Where(e => e.EventId == eventId);
        var nextSortOrder = (await existing.MaxAsync(e => (int?)e.SortOrder, cancellationToken) ?? -1) + 1;
        var needsMainImage = !await existing.AnyAsync(e => e.IsPrimary, cancellationToken);

        // Copies without navigations to the event, so EF does not try to insert it.
        List<EventImage> assignments =
        [
            .. images.Select((image, index) => new EventImage
            {
                EventId = eventId,
                SortOrder = nextSortOrder + index,
                IsPrimary = needsMainImage && index == 0,
                Image = new Image
                {
                    FileName = image.Image.FileName,
                    Description = image.Image.Description,
                    ContentType = image.Image.ContentType,
                    Length = image.Image.Length,
                },
            }),
        ];
        db.EventImages.AddRange(assignments);
        await db.SaveChangesAsync(cancellationToken);

        // The content has no navigation to its image (see ImageContentConfiguration), so it needs the generated id.
        // One image per statement: several large images in one batch could exceed max_allowed_packet.
        for (var i = 0; i < assignments.Count; i++)
        {
            db.ImageContents.Add(new ImageContent { ImageId = assignments[i].ImageId, Data = images[i].Data });
            await db.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return [.. assignments.Select(Detached)];
    }

    /// <inheritdoc />
    public async Task<EventImage?> GetAsync(int eventId, int imageId, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);

        return await Assignment(db, eventId, imageId)
            .AsNoTracking()
            .Include(e => e.Image)
            .SingleOrDefaultAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> UpdateAsync(EventImage assignment, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(assignment);

        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        // Same lock as an upload, which decides under it whether a new image becomes the main image: without it, an
        // upload could miss this not yet committed main image and the event would end up with two.
        if (!await EventRowLock.TryLockAsync(db, assignment.EventId, cancellationToken))
        {
            // The event is gone, and with it its images.
            await transaction.RollbackAsync(cancellationToken);
            return false;
        }

        if (assignment.IsPrimary)
        {
            await db.EventImages
                .Where(e => e.EventId == assignment.EventId && e.IsPrimary)
                .ExecuteUpdateAsync(setters => setters.SetProperty(e => e.IsPrimary, false), cancellationToken);
        }

        var updated = await Assignment(db, assignment.EventId, assignment.ImageId).ExecuteUpdateAsync(
            setters => setters
                .SetProperty(e => e.SortOrder, assignment.SortOrder)
                .SetProperty(e => e.IsPrimary, assignment.IsPrimary),
            cancellationToken);

        if (updated == 0)
        {
            // Unknown image: also undo clearing the main image of the event.
            await transaction.RollbackAsync(cancellationToken);
            return false;
        }

        var description = assignment.Image?.Description;
        await db.Images
            .Where(i => i.ImageId == assignment.ImageId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(i => i.Description, description), cancellationToken);

        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    /// <inheritdoc />
    public async Task<bool> DeleteAsync(int eventId, int imageId, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);

        // Deleting the image removes its data and its assignment (ON DELETE CASCADE).
        var deleted = await db.Images
            .Where(i => i.ImageId == imageId && db.EventImages.Any(e => e.ImageId == i.ImageId && e.EventId == eventId))
            .ExecuteDeleteAsync(cancellationToken);
        return deleted > 0;
    }

    /// <inheritdoc />
    public async Task<bool> ContainsAsync(int eventId, int imageId, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);

        return await Assignment(db, eventId, imageId).AnyAsync(cancellationToken);
    }

    private static IQueryable<EventImage> Assignment(SchuelerfirmaDbContext db, int eventId, int imageId) =>
        db.EventImages.Where(e => e.ImageId == imageId && e.EventId == eventId);

    private static EventImage Detached(EventImage assignment) => new()
    {
        ImageId = assignment.ImageId,
        EventId = assignment.EventId,
        SortOrder = assignment.SortOrder,
        IsPrimary = assignment.IsPrimary,
        Image = new Image
        {
            ImageId = assignment.Image!.ImageId,
            FileName = assignment.Image.FileName,
            Description = assignment.Image.Description,
            ContentType = assignment.Image.ContentType,
            Length = assignment.Image.Length,
        },
    };
}
