using System.Globalization;
using Microsoft.Extensions.Time.Testing;
using Schuelerfirma.Api.Application.Events;

namespace Schuelerfirma.Api.Tests.Events;

/// <summary>The conversion of "now" to Berlin local time, including summer time and its changes.</summary>
public class BerlinTimeTests
{
    [Theory]
    // Winter time (CET, UTC+1).
    [InlineData("2026-12-05T17:00:00Z", "2026-12-05", "18:00")]
    // Summer time (CEST, UTC+2).
    [InlineData("2026-07-01T16:00:00Z", "2026-07-01", "18:00")]
    // Day boundary: still the same day in UTC, already the next day in Berlin.
    [InlineData("2026-12-05T22:59:00Z", "2026-12-05", "23:59")]
    [InlineData("2026-12-05T23:00:00Z", "2026-12-06", "00:00")]
    [InlineData("2026-07-01T21:59:00Z", "2026-07-01", "23:59")]
    [InlineData("2026-07-01T22:00:00Z", "2026-07-02", "00:00")]
    // New year: the year changes in Berlin an hour before UTC.
    [InlineData("2026-12-31T23:30:00Z", "2027-01-01", "00:30")]
    // Summer time starts on 29 March 2026 at 02:00, the clock jumps to 03:00.
    [InlineData("2026-03-29T00:59:00Z", "2026-03-29", "01:59")]
    [InlineData("2026-03-29T01:00:00Z", "2026-03-29", "03:00")]
    // Summer time ends on 25 October 2026 at 03:00, the clock goes back to 02:00.
    [InlineData("2026-10-25T00:59:00Z", "2026-10-25", "02:59")]
    [InlineData("2026-10-25T01:00:00Z", "2026-10-25", "02:00")]
    public void ToLocal_ConvertsToBerlinTime(string utc, string expectedDate, string expectedTime)
    {
        var local = BerlinTime.ToLocal(DateTimeOffset.Parse(utc, CultureInfo.InvariantCulture));

        Assert.Equal(DateOnly.Parse(expectedDate, CultureInfo.InvariantCulture), local.Date);
        Assert.Equal(TimeOnly.Parse(expectedTime, CultureInfo.InvariantCulture), local.Time);
    }

    [Fact]
    public void ToLocal_CutsTheTimeToWholeMinutes()
    {
        var local = BerlinTime.ToLocal(new DateTimeOffset(2026, 12, 5, 17, 0, 59, 999, TimeSpan.Zero));

        Assert.Equal(new TimeOnly(18, 0), local.Time);
    }

    [Fact]
    public void ToLocal_DoesNotDependOnTheOffsetOfTheMoment()
    {
        var utc = BerlinTime.ToLocal(new DateTimeOffset(2026, 12, 5, 17, 0, 0, TimeSpan.Zero));
        var newYork = BerlinTime.ToLocal(new DateTimeOffset(2026, 12, 5, 12, 0, 0, TimeSpan.FromHours(-5)));

        Assert.Equal(utc, newYork);
    }

    [Fact]
    public void Now_UsesTheTimeProvider()
    {
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 7, 1, 22, 30, 0, TimeSpan.Zero));

        Assert.Equal(new LocalNow(new DateOnly(2026, 7, 2), new TimeOnly(0, 30)), BerlinTime.Now(time));
    }
}
