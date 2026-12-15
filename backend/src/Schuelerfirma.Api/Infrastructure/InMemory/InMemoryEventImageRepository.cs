using Schuelerfirma.Api.Application.Abstractions;
using Schuelerfirma.Api.Application.Images;
using Schuelerfirma.Api.Domain;

namespace Schuelerfirma.Api.Infrastructure.InMemory;

/// <summary>In-memory <see cref="IEventImageRepository"/> for development and tests.</summary>
public sealed class InMemoryEventImageRepository(InMemoryStore store) : IEventImageRepository
{
    /// <inheritdoc />
    public Task<IReadOnlyList<EventImage>> AddAsync(
        int eventId, IReadOnlyList<NewImage> images, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(images);

        // The lock plays the part of the transaction and of the locked event row.
        lock (store.Sync)
        {
            if (!store.Events.Exists(e => e.EventId == eventId))
            {
                throw new ReferencedEntityNotFoundException(nameof(Event));
            }

            var existing = store.EventImages.Where(e => e.EventId == eventId).ToList();
            var nextSortOrder = existing.Count == 0 ? 0 : existing.Max(e => e.SortOrder) + 1;
            var needsMainImage = !existing.Exists(e => e.IsPrimary);

            var added = new List<EventImage>(images.Count);
            foreach (var (image, data) in images)
            {
                var storedImage = InMemoryStore.Copy(image);
                storedImage.ImageId = ++store.LastImageId;
                var storedAssignment = new EventImage
                {
                    ImageId = storedImage.ImageId,
                    EventId = eventId,
                    SortOrder = nextSortOrder + added.Count,
                    IsPrimary = needsMainImage && added.Count == 0,
                };

                store.Images.Add(storedImage);
                store.ImageContents[storedImage.ImageId] = new ImageContent { ImageId = storedImage.ImageId, Data = [.. data] };
                store.EventImages.Add(storedAssignment);
                added.Add(store.Materialize(storedAssignment));
            }

            return Task.FromResult<IReadOnlyList<EventImage>>(added);
        }
    }

    /// <inheritdoc />
    public Task<EventImage?> GetAsync(int eventId, int imageId, CancellationToken cancellationToken = default)
    {
        lock (store.Sync)
        {
            var stored = Find(eventId, imageId);
            return Task.FromResult(stored is null ? null : store.Materialize(stored));
        }
    }

    /// <inheritdoc />
    public Task<bool> UpdateAsync(EventImage assignment, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(assignment);

        lock (store.Sync)
        {
            var stored = Find(assignment.EventId, assignment.ImageId);
            if (stored is null)
            {
                return Task.FromResult(false);
            }

            if (assignment.IsPrimary)
            {
                foreach (var other in store.EventImages.Where(e => e.EventId == stored.EventId))
                {
                    other.IsPrimary = false;
                }
            }

            stored.SortOrder = assignment.SortOrder;
            stored.IsPrimary = assignment.IsPrimary;
            store.Images.Single(i => i.ImageId == stored.ImageId).Description = assignment.Image?.Description;
            return Task.FromResult(true);
        }
    }

    /// <inheritdoc />
    public Task<bool> DeleteAsync(int eventId, int imageId, CancellationToken cancellationToken = default)
    {
        lock (store.Sync)
        {
            if (Find(eventId, imageId) is null)
            {
                return Task.FromResult(false);
            }

            store.RemoveImage(imageId);
            return Task.FromResult(true);
        }
    }

    /// <inheritdoc />
    public Task<bool> ContainsAsync(int eventId, int imageId, CancellationToken cancellationToken = default)
    {
        lock (store.Sync)
        {
            return Task.FromResult(Find(eventId, imageId) is not null);
        }
    }

    // Called inside the lock.
    private EventImage? Find(int eventId, int imageId) =>
        store.EventImages.Find(e => e.ImageId == imageId && e.EventId == eventId);
}
