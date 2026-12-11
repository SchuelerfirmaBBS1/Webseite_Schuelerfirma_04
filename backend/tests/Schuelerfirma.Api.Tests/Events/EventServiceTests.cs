using System.Globalization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Schuelerfirma.Api.Application.Events;
using Schuelerfirma.Api.Application.Products;
using Schuelerfirma.Api.Domain;
using Schuelerfirma.Api.Infrastructure.InMemory;

namespace Schuelerfirma.Api.Tests.Events;

/// <summary>
/// <see cref="EventService"/> with a fake clock: which events are upcoming or past at a given moment (in UTC, as the
/// server clock gives it), and the validation of the input.
/// </summary>
public class EventServiceTests
{
    private const int Actor = 7;

    private readonly FakeTimeProvider time = new();
    private readonly InMemoryStore store = new();

    private EventService Service() => new(new InMemoryEventRepository(store), time, NullLogger<EventService>.Instance);

    private static EventInput Input(
        string startDate, string? startTime = null, string? endDate = null, string? endTime = null, string name = "Basar") => new(
            name,
            "Selbstgemachtes",
            "Aula",
            DateOnly.Parse(startDate, CultureInfo.InvariantCulture),
            startTime is null ? null : TimeOnly.Parse(startTime, CultureInfo.InvariantCulture),
            endDate is null ? null : DateOnly.Parse(endDate, CultureInfo.InvariantCulture),
            endTime is null ? null : TimeOnly.Parse(endTime, CultureInfo.InvariantCulture));

    private async Task CreateAsync(EventInput input)
    {
        var result = await Service().CreateEventAsync(Actor, input);
        Assert.Equal(CatalogError.None, result.Error);
    }

    /// <summary>Sets the clock to a moment in UTC.</summary>
    private void SetUtc(string utc) => time.SetUtcNow(DateTimeOffset.Parse(utc, CultureInfo.InvariantCulture));

    private async Task<string> StateAsync(string name = "Basar")
    {
        var service = Service();
        var upcoming = (await service.GetEventsAsync(EventListMode.Upcoming)).Any(e => e.Name == name);
        var past = (await service.GetEventsAsync(EventListMode.Past)).Any(e => e.Name == name);
        Assert.NotEqual(upcoming, past);
        return upcoming ? "upcoming" : "past";
    }

    // ---- upcoming or past ----

    [Fact]
    public async Task AnEventWithoutEnd_IsUpcomingUntilMidnightAfterItsDay()
    {
        await CreateAsync(Input("2026-12-05", "17:00"));

        SetUtc("2026-12-05T22:59:00Z"); // 23:59 in Berlin
        Assert.Equal("upcoming", await StateAsync());

        SetUtc("2026-12-05T23:00:00Z"); // 00:00 on 6 December in Berlin
        Assert.Equal("past", await StateAsync());
    }

    [Fact]
    public async Task AnAllDayEvent_CountsAsUpcomingTheWholeDay()
    {
        await CreateAsync(Input("2026-12-05"));

        SetUtc("2026-12-04T23:00:00Z"); // 00:00 on 5 December in Berlin
        Assert.Equal("upcoming", await StateAsync());

        SetUtc("2026-12-05T22:59:59Z");
        Assert.Equal("upcoming", await StateAsync());
    }

    [Fact]
    public async Task AnEndTimeOnTheSameDay_EndsTheEventAtThatTime()
    {
        await CreateAsync(Input("2026-12-05", "10:00", endTime: "12:00"));

        SetUtc("2026-12-05T10:59:59Z"); // 11:59:59 in Berlin
        Assert.Equal("upcoming", await StateAsync());

        SetUtc("2026-12-05T11:00:00Z"); // 12:00 in Berlin
        Assert.Equal("past", await StateAsync());
    }

    [Fact]
    public async Task ARunningMultiDayEvent_IsUpcoming_UntilItsEnd()
    {
        await CreateAsync(Input("2026-12-04", "20:00", "2026-12-06", "02:00"));

        SetUtc("2026-12-05T12:00:00Z");
        Assert.Equal("upcoming", await StateAsync());

        SetUtc("2026-12-06T01:00:00Z"); // 02:00 on 6 December in Berlin
        Assert.Equal("past", await StateAsync());
    }

    [Fact]
    public async Task TheDayBoundary_IsMidnightInBerlin_InSummerTime()
    {
        await CreateAsync(Input("2026-07-01"));

        SetUtc("2026-07-01T21:59:00Z"); // 23:59 CEST
        Assert.Equal("upcoming", await StateAsync());

        SetUtc("2026-07-01T22:00:00Z"); // 00:00 CEST on 2 July, still 1 July in UTC
        Assert.Equal("past", await StateAsync());
    }

    [Fact]
    public async Task AnEndRightAfterTheChangeToSummerTime_UsesTheNewOffset()
    {
        // 29 March 2026: at 02:00 CET the clock jumps to 03:00 CEST.
        await CreateAsync(Input("2026-03-29", "01:00", endTime: "03:30"));

        SetUtc("2026-03-29T01:29:00Z"); // 03:29 CEST (with the old offset it would be 02:29)
        Assert.Equal("upcoming", await StateAsync());

        SetUtc("2026-03-29T01:30:00Z"); // 03:30 CEST
        Assert.Equal("past", await StateAsync());
    }

    [Fact]
    public async Task AnEndRightAfterTheChangeToWinterTime_UsesTheNewOffset()
    {
        // 25 October 2026: at 03:00 CEST the clock goes back to 02:00 CET.
        await CreateAsync(Input("2026-10-25", "01:00", endTime: "02:30"));

        SetUtc("2026-10-25T00:29:00Z"); // 02:29 CEST, the first 02:29 of the night
        Assert.Equal("upcoming", await StateAsync());

        SetUtc("2026-10-25T00:30:00Z"); // 02:30 CEST: ended at the first 02:30 (the end has no offset of its own)
        Assert.Equal("past", await StateAsync());
    }

    [Fact]
    public async Task Lists_ContainAllEvents_InTheOrderOfTheRepository()
    {
        SetUtc("2026-12-01T12:00:00Z");
        await CreateAsync(Input("2026-12-10", "09:00", name: "B"));
        await CreateAsync(Input("2026-12-10", name: "A"));
        await CreateAsync(Input("2026-11-20", name: "Z"));

        Assert.Equal(["A", "B"], (await Service().GetEventsAsync(EventListMode.Upcoming)).Select(e => e.Name));
        Assert.Equal(["Z"], (await Service().GetEventsAsync(EventListMode.Past)).Select(e => e.Name));
    }

    // ---- validation ----

    [Theory]
    [InlineData("2026-12-05", "18:00", "2026-12-05", "18:00")] // ends exactly when it starts
    [InlineData("2026-12-05", "18:00", null, "20:00")] // end time without end date: same day
    [InlineData("2026-12-05", "18:00", "2026-12-06", "02:00")] // over midnight
    [InlineData("2026-12-05", null, "2026-12-07", null)] // several whole days
    [InlineData("2026-12-05", "18:00", "2026-12-06", null)] // until the end of the next day
    public async Task ValidStartsAndEnds_AreAccepted(string startDate, string? startTime, string? endDate, string? endTime)
    {
        var result = await Service().CreateEventAsync(Actor, Input(startDate, startTime, endDate, endTime));

        Assert.Equal(CatalogError.None, result.Error);
    }

    [Theory]
    [InlineData("2026-12-05", null, null, "20:00", "EndTime", EventRules.EndTimeWithoutStartTimeMessage)]
    [InlineData("2026-12-05", null, "2026-12-06", "20:00", "EndTime", EventRules.EndTimeWithoutStartTimeMessage)]
    [InlineData("2026-12-05", null, "2026-12-04", null, "EndDate", EventRules.EndDateBeforeStartMessage)]
    [InlineData("2026-12-05", "18:00", "2026-12-04", "20:00", "EndDate", EventRules.EndDateBeforeStartMessage)]
    [InlineData("2026-12-05", "18:00", null, "17:59", "EndTime", EventRules.EndTimeBeforeStartMessage)]
    [InlineData("2026-12-05", "18:00", "2026-12-05", "17:00", "EndTime", EventRules.EndTimeBeforeStartMessage)]
    [InlineData("2026-12-05", "18:00:30", null, null, "StartTime", EventRules.WholeMinutesMessage)]
    [InlineData("2026-12-05", "18:00", null, "19:00:01", "EndTime", EventRules.WholeMinutesMessage)]
    public async Task InvalidStartsAndEnds_AreRejectedAtTheField(
        string startDate, string? startTime, string? endDate, string? endTime, string field, string message)
    {
        var result = await Service().CreateEventAsync(Actor, Input(startDate, startTime, endDate, endTime));

        Assert.Equal((CatalogError.Invalid, field, message), (result.Error, result.Field, result.Message));
        Assert.Empty(store.Events);
    }

    [Theory]
    [InlineData("   ", "Aula", "Name")]
    [InlineData("Basar", " ", "Location")]
    public async Task BlankNameOrLocation_IsRejected(string name, string location, string field)
    {
        var input = Input("2026-12-05") with { Name = name, Location = location };

        var result = await Service().CreateEventAsync(Actor, input);

        Assert.Equal((CatalogError.Invalid, field), (result.Error, result.Field));
    }

    [Fact]
    public async Task TooLongTexts_AreRejected()
    {
        var service = Service();

        Assert.Equal("Name", (await service.CreateEventAsync(Actor, Input("2026-12-05") with { Name = new string('a', 201) })).Field);
        Assert.Equal("Location", (await service.CreateEventAsync(Actor, Input("2026-12-05") with { Location = new string('a', 201) })).Field);
        Assert.Equal("Description", (await service.CreateEventAsync(Actor, Input("2026-12-05") with { Description = new string('a', 4001) })).Field);
    }

    [Fact]
    public async Task Texts_AreTrimmed_AndABlankDescriptionIsStoredAsNone()
    {
        var input = Input("2026-12-05") with { Name = "  Basar  ", Location = " Aula ", Description = "   " };

        var created = (await Service().CreateEventAsync(Actor, input)).Value!;

        Assert.Equal(("Basar", "Aula", (string?)null), (created.Name, created.Location, created.Description));
    }

    // ---- update and delete ----

    [Fact]
    public async Task Update_ReplacesTheFields_AndReturnsTheChangedEvent()
    {
        var service = Service();
        var created = (await service.CreateEventAsync(Actor, Input("2026-12-05", "18:00"))).Value!;

        var result = await service.UpdateEventAsync(Actor, created.EventId, Input("2026-12-12", name: "Basar, verschoben"));

        Assert.Equal(CatalogError.None, result.Error);
        Assert.Equal(("Basar, verschoben", new DateOnly(2026, 12, 12), (TimeOnly?)null), (result.Value!.Name, result.Value.StartDate, result.Value.StartTime));
    }

    [Fact]
    public async Task Update_OfAnUnknownEvent_IsNotFound_AlsoWithInvalidInput()
    {
        var service = Service();

        Assert.Equal(CatalogError.NotFound, (await service.UpdateEventAsync(Actor, 9999, Input("2026-12-05"))).Error);
        Assert.Equal(CatalogError.NotFound, (await service.UpdateEventAsync(Actor, 9999, Input("2026-12-05", endTime: "12:00"))).Error);
    }

    [Fact]
    public async Task Update_WithInvalidInput_ChangesNothing()
    {
        var service = Service();
        var created = (await service.CreateEventAsync(Actor, Input("2026-12-05", "18:00"))).Value!;

        var result = await service.UpdateEventAsync(Actor, created.EventId, Input("2026-12-05", "18:00", "2026-12-01"));

        Assert.Equal((CatalogError.Invalid, "EndDate"), (result.Error, result.Field));
        Assert.Null((await service.GetEventAsync(created.EventId))!.EndDate);
    }

    [Fact]
    public async Task Delete_RemovesTheEvent_AndAnUnknownEventIsNotFound()
    {
        var service = Service();
        var created = (await service.CreateEventAsync(Actor, Input("2026-12-05"))).Value!;

        Assert.Equal(CatalogError.None, (await service.DeleteEventAsync(Actor, created.EventId)).Error);
        Assert.Null(await service.GetEventAsync(created.EventId));
        Assert.Equal(CatalogError.NotFound, (await service.DeleteEventAsync(Actor, created.EventId)).Error);
    }
}
