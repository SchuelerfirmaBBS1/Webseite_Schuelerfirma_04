using Schuelerfirma.Api.Application.Abstractions;
using Schuelerfirma.Api.Application.Auth;
using Schuelerfirma.Api.Application.Products;
using Schuelerfirma.Api.Domain;

namespace Schuelerfirma.Api.Application.Events;

/// <summary>Which events a list shows.</summary>
public enum EventListMode
{
    /// <summary>Events that have not ended yet, including running ones; soonest first.</summary>
    Upcoming,

    /// <summary>Events that have ended; most recent first.</summary>
    Past,
}

/// <summary>
/// Events (#14): what visitors read and what the team changes in the admin area. Controllers only translate into
/// HTTP; validation (<see cref="EventRules"/>), the time of "now" and the log entries live here.
/// </summary>
/// <remarks>
/// Every event is public at once. "Now" comes from the injected <see cref="TimeProvider"/> and is converted to Berlin
/// local time once (<see cref="BerlinTime.Now"/>); the repository compares it with the stored local dates and times.
/// Results use <see cref="CatalogResult{T}"/> like the products, so the controllers answer errors the same way.
/// </remarks>
public sealed class EventService(
    IEventRepository events,
    TimeProvider timeProvider,
    ILogger<EventService> logger)
{
    // ---- visitors ----

    /// <summary>All upcoming or all past events at this moment (no paging), in the order of the mode.</summary>
    public Task<IReadOnlyList<Event>> GetEventsAsync(EventListMode mode, CancellationToken cancellationToken = default)
    {
        var now = BerlinTime.Now(timeProvider);
        return mode == EventListMode.Past
            ? events.GetPastAsync(now, cancellationToken)
            : events.GetUpcomingAsync(now, cancellationToken);
    }

    /// <summary>The event with its images, or <c>null</c>.</summary>
    public Task<Event?> GetEventAsync(int eventId, CancellationToken cancellationToken = default) =>
        events.GetByIdAsync(eventId, cancellationToken);

    // ---- admin area ----

    /// <summary>Creates an event; it is public at once.</summary>
    /// <param name="actingUserId">The user who does this (for the log).</param>
    /// <param name="input">The fields of the event.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The new event; invalid with the field name.</returns>
    public async Task<CatalogResult<Event>> CreateEventAsync(
        int actingUserId, EventInput input, CancellationToken cancellationToken = default)
    {
        var check = EventRules.Check(input);
        if (!check.IsValid)
        {
            return CatalogResult<Event>.Invalid(check.Field!, check.Message!);
        }

        var created = check.Event!;
        await events.AddAsync(created, cancellationToken);

        logger.LogInformation(
            "User {ActorId} created event {EventName} (id {EventId}) on {StartDate}",
            actingUserId, LogText.Safe(created.Name), created.EventId, created.StartDate);
        return CatalogResult<Event>.Success(await events.GetByIdAsync(created.EventId, cancellationToken));
    }

    /// <summary>Replaces all editable fields of an event; its images stay as they are.</summary>
    /// <returns>The changed event; invalid with the field name, or not found.</returns>
    public async Task<CatalogResult<Event>> UpdateEventAsync(
        int actingUserId, int eventId, EventInput input, CancellationToken cancellationToken = default)
    {
        var check = EventRules.Check(input);
        if (!check.IsValid)
        {
            // An unknown event is reported before invalid input, like for products.
            return await events.GetByIdAsync(eventId, cancellationToken) is null
                ? CatalogResult<Event>.NotFound
                : CatalogResult<Event>.Invalid(check.Field!, check.Message!);
        }

        var changed = check.Event!;
        changed.EventId = eventId;
        if (!await events.UpdateAsync(changed, cancellationToken))
        {
            return CatalogResult<Event>.NotFound;
        }

        logger.LogInformation("User {ActorId} changed event {EventId}", actingUserId, eventId);
        return await events.GetByIdAsync(eventId, cancellationToken) is { } updated
            ? CatalogResult<Event>.Success(updated)
            : CatalogResult<Event>.NotFound;
    }

    /// <summary>Deletes an event together with its images (records and image data).</summary>
    /// <returns>On success the event as it was before, including its images; otherwise not found.</returns>
    public async Task<CatalogResult<Event>> DeleteEventAsync(
        int actingUserId, int eventId, CancellationToken cancellationToken = default)
    {
        var existing = await events.GetByIdAsync(eventId, cancellationToken);
        if (existing is null || !await events.DeleteAsync(eventId, cancellationToken))
        {
            return CatalogResult<Event>.NotFound;
        }

        logger.LogInformation(
            "User {ActorId} deleted event {EventName} (id {EventId}) with {ImageCount} images",
            actingUserId, LogText.Safe(existing.Name), eventId, existing.Images.Count);
        return CatalogResult<Event>.Success(existing);
    }
}
