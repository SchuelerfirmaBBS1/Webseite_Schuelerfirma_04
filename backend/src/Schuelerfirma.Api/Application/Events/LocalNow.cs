namespace Schuelerfirma.Api.Application.Events;

/// <summary>
/// The current moment as local date and time in Berlin, the time zone in which events are entered. Computed once per
/// request by <see cref="BerlinTime.Now"/> and handed to the repository, which compares it with the stored local
/// dates and times of the events.
/// </summary>
/// <param name="Date">Today in Berlin.</param>
/// <param name="Time">The time of day in Berlin (whole minutes).</param>
public readonly record struct LocalNow(DateOnly Date, TimeOnly Time);
