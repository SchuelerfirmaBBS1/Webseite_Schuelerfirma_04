using Schuelerfirma.Api.Application.Events;
using Schuelerfirma.Api.Domain;

namespace Schuelerfirma.Api.Application.Abstractions;

/// <summary>
/// Storage for events. Returned events are detached copies with <see cref="Event.Images"/> (ordered by
/// <see cref="EventImage.SortOrder"/>, each with its <see cref="Image"/>) loaded.
/// </summary>
/// <remarks>
/// <para>
/// Upcoming and past are decided in the queries, not by the callers, so the EF Core implementation filters and sorts
/// in SQL. The caller passes "now" as local date and time in Berlin (<see cref="BerlinTime.Now"/>); the repository
/// reads no clock. An event is <b>past</b> if its last day (<see cref="Event.EndDate"/>, otherwise
/// <see cref="Event.StartDate"/>) is before today, or is today and has an <see cref="Event.EndTime"/> that is not
/// after the current time. Everything else, including running events, is <b>upcoming</b>.
/// </para>
/// <para>
/// Order: upcoming by <see cref="Event.StartDate"/>, then <see cref="Event.StartTime"/>, then id, ascending; all-day
/// events (no start time) come before the events with a time on the same day. Past events in exactly the reverse
/// order. The contract tests hold every implementation to these rules.
/// </para>
/// <para>
/// EF Core: the images of an event (records, data and assignments) are deleted together with it.
/// </para>
/// </remarks>
public interface IEventRepository
{
    /// <summary>Returns the events that have not ended at <paramref name="now"/>, soonest first.</summary>
    Task<IReadOnlyList<Event>> GetUpcomingAsync(LocalNow now, CancellationToken cancellationToken = default);

    /// <summary>Returns the events that have ended at <paramref name="now"/>, most recent first.</summary>
    Task<IReadOnlyList<Event>> GetPastAsync(LocalNow now, CancellationToken cancellationToken = default);

    /// <summary>Returns the event with the given id, or <c>null</c>.</summary>
    Task<Event?> GetByIdAsync(int eventId, CancellationToken cancellationToken = default);

    /// <summary>Saves a new event (without images) and sets <see cref="Event.EventId"/> on <paramref name="event"/>.</summary>
    Task AddAsync(Event @event, CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves <see cref="Event.Name"/>, <see cref="Event.Description"/>, <see cref="Event.Location"/> and the dates and
    /// times of the event. Images are left alone.
    /// </summary>
    /// <returns><c>false</c> if the event does not exist.</returns>
    Task<bool> UpdateAsync(Event @event, CancellationToken cancellationToken = default);

    /// <summary>Deletes the event together with its images and their image data.</summary>
    /// <returns><c>false</c> if the event does not exist.</returns>
    Task<bool> DeleteAsync(int eventId, CancellationToken cancellationToken = default);
}
