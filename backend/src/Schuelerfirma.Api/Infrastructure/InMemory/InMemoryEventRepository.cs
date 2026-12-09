using Schuelerfirma.Api.Application.Abstractions;
using Schuelerfirma.Api.Application.Events;
using Schuelerfirma.Api.Domain;

namespace Schuelerfirma.Api.Infrastructure.InMemory;

/// <summary>In-memory <see cref="IEventRepository"/> for development and tests.</summary>
public sealed class InMemoryEventRepository(InMemoryStore store) : IEventRepository
{
    /// <inheritdoc />
    public Task<IReadOnlyList<Event>> GetUpcomingAsync(LocalNow now, CancellationToken cancellationToken = default)
    {
        lock (store.Sync)
        {
            // The default comparer puts null first in ascending order, like MySQL: all-day events before those with
            // a time on the same day.
            IReadOnlyList<Event> events =
            [
                .. store.Events
                    .Where(e => !HasEnded(e, now))
                    .OrderBy(e => e.StartDate)
                    .ThenBy(e => e.StartTime)
                    .ThenBy(e => e.EventId)
                    .Select(store.Materialize),
            ];
            return Task.FromResult(events);
        }
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<Event>> GetPastAsync(LocalNow now, CancellationToken cancellationToken = default)
    {
        lock (store.Sync)
        {
            // Exactly the reverse of the upcoming order; null comes last in descending order, like in MySQL.
            IReadOnlyList<Event> events =
            [
                .. store.Events
                    .Where(e => HasEnded(e, now))
                    .OrderByDescending(e => e.StartDate)
                    .ThenByDescending(e => e.StartTime)
                    .ThenByDescending(e => e.EventId)
                    .Select(store.Materialize),
            ];
            return Task.FromResult(events);
        }
    }

    /// <inheritdoc />
    public Task<Event?> GetByIdAsync(int eventId, CancellationToken cancellationToken = default)
    {
        lock (store.Sync)
        {
            var stored = store.Events.Find(e => e.EventId == eventId);
            return Task.FromResult(stored is null ? null : store.Materialize(stored));
        }
    }

    /// <inheritdoc />
    public Task AddAsync(Event @event, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(@event);

        lock (store.Sync)
        {
            var stored = CopyFields(@event, new Event { EventId = ++store.LastEventId });
            store.Events.Add(stored);
            @event.EventId = stored.EventId;
            return Task.CompletedTask;
        }
    }

    /// <inheritdoc />
    public Task<bool> UpdateAsync(Event @event, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(@event);

        lock (store.Sync)
        {
            var stored = store.Events.Find(e => e.EventId == @event.EventId);
            if (stored is null)
            {
                return Task.FromResult(false);
            }

            CopyFields(@event, stored);
            return Task.FromResult(true);
        }
    }

    /// <inheritdoc />
    public Task<bool> DeleteAsync(int eventId, CancellationToken cancellationToken = default)
    {
        lock (store.Sync)
        {
            if (store.Events.RemoveAll(e => e.EventId == eventId) == 0)
            {
                return Task.FromResult(false);
            }

            // Deleting the event deletes its images; nothing else uses them.
            foreach (var imageId in store.EventImages.Where(e => e.EventId == eventId).Select(e => e.ImageId).ToList())
            {
                store.RemoveImage(imageId);
            }

            return Task.FromResult(true);
        }
    }

    // The same rule as the SQL filter of EfEventRepository.
    private static bool HasEnded(Event e, LocalNow now)
    {
        var lastDay = e.EndDate ?? e.StartDate;
        return lastDay < now.Date || (lastDay == now.Date && e.EndTime is { } endTime && endTime <= now.Time);
    }

    private static Event CopyFields(Event source, Event target)
    {
        target.Name = source.Name;
        target.Description = source.Description;
        target.Location = source.Location;
        target.StartDate = source.StartDate;
        target.StartTime = source.StartTime;
        target.EndDate = source.EndDate;
        target.EndTime = source.EndTime;
        return target;
    }
}
