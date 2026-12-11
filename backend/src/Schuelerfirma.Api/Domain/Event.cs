namespace Schuelerfirma.Api.Domain;

/// <summary>
/// An event of the student company (e.g. a sale at the school fair). Every event is public at once; there is no flag
/// to hide it.
/// </summary>
/// <remarks>
/// <para>
/// Unlike other points in time in this application, start and end are <b>local dates and times in Berlin</b>
/// (date plus optional time of day), not UTC: an event "on 5 December at 18:00" stays at 18:00 whatever the
/// offset to UTC is, and an all-day event has no time at all. The frontend type <c>Event</c> uses the same shape.
/// </para>
/// <para>
/// Rules (checked by the service): <see cref="EndTime"/> only together with <see cref="StartTime"/>; an
/// <see cref="EndTime"/> without <see cref="EndDate"/> ends on the start day; the end is never before the start.
/// An event ends on <see cref="EndDate"/> (or <see cref="StartDate"/>) at <see cref="EndTime"/>, without end time at
/// midnight after that day.
/// </para>
/// </remarks>
public class Event
{
    /// <summary>Maximum length of <see cref="Name"/>.</summary>
    public const int NameMaxLength = 200;

    /// <summary>Maximum length of <see cref="Location"/>.</summary>
    public const int LocationMaxLength = 200;

    /// <summary>Maximum length of <see cref="Description"/>.</summary>
    public const int DescriptionMaxLength = 4000;

    /// <summary>Primary key.</summary>
    public int EventId { get; set; }

    /// <summary>Name; plain text, never HTML.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Optional description; plain text, never HTML.</summary>
    public string? Description { get; set; }

    /// <summary>Where the event takes place; plain text, never HTML.</summary>
    public string Location { get; set; } = string.Empty;

    /// <summary>Day the event starts (Berlin).</summary>
    public DateOnly StartDate { get; set; }

    /// <summary>Time the event starts (Berlin, hours and minutes), or <c>null</c> for an all-day event.</summary>
    public TimeOnly? StartTime { get; set; }

    /// <summary>Last day of the event (Berlin), or <c>null</c> if it ends on <see cref="StartDate"/>.</summary>
    public DateOnly? EndDate { get; set; }

    /// <summary>Time the event ends (Berlin, hours and minutes), or <c>null</c> if it lasts until the end of the day.</summary>
    public TimeOnly? EndTime { get; set; }

    /// <summary>
    /// The images of the event with their position, ordered by <see cref="EventImage.SortOrder"/> and with
    /// <see cref="EventImage.Image"/> loaded when loaded by a repository.
    /// </summary>
    public ICollection<EventImage> Images { get; set; } = [];
}
