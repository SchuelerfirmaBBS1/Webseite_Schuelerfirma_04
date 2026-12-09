namespace Schuelerfirma.Api.Application.Events;

/// <summary>
/// Converts the current moment into local date and time in Berlin (<c>Europe/Berlin</c>, with summer time). Events
/// are stored in Berlin local time, so "now" is converted once in C# and the database compares local with local; it
/// never needs time zone tables (<c>CONVERT_TZ</c>) or an extra column.
/// </summary>
/// <remarks>
/// The IANA id works on Linux (tzdata is part of the .NET runtime images) and on Windows (ICU, .NET 6 and later).
/// </remarks>
public static class BerlinTime
{
    /// <summary>IANA id of the time zone in which events are entered.</summary>
    public const string TimeZoneId = "Europe/Berlin";

    private static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById(TimeZoneId);

    /// <summary>Today and the time of day in Berlin, according to <paramref name="timeProvider"/>.</summary>
    public static LocalNow Now(TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        return ToLocal(timeProvider.GetUtcNow());
    }

    /// <summary>The local date and time in Berlin at <paramref name="moment"/>, the time cut to whole minutes.</summary>
    /// <remarks>
    /// Event times have whole minutes, so cutting off seconds changes no comparison (an event ending at 18:00 is past
    /// from 18:00:00 on, either way). It keeps the database from rounding a parameter with fractions of a second to
    /// the <c>time(0)</c> column, which could end an event up to half a second early.
    /// </remarks>
    public static LocalNow ToLocal(DateTimeOffset moment)
    {
        var local = TimeZoneInfo.ConvertTime(moment, Zone).DateTime;
        return new LocalNow(DateOnly.FromDateTime(local), new TimeOnly(local.Hour, local.Minute));
    }
}
