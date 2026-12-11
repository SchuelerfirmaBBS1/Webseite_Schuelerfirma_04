using System.Globalization;
using Schuelerfirma.Api.Application.Events;
using Schuelerfirma.Api.Domain;

namespace Schuelerfirma.Api.Tests.Persistence;

/// <summary>
/// Contract of <c>IEventRepository</c>: storing events with local dates and times, the split into upcoming and past,
/// and the order of both lists – the same for MySQL and in-memory.
/// </summary>
public abstract class EventRepositoryContractTests : RepositoryContractTests
{
    /// <summary>"Now" for most tests: Saturday, 5 December 2026, 18:00 in Berlin.</summary>
    private static readonly LocalNow SaturdayEvening = At("2026-12-05", "18:00");

    private static LocalNow At(string date, string time) => new(
        DateOnly.Parse(date, CultureInfo.InvariantCulture), TimeOnly.Parse(time, CultureInfo.InvariantCulture));

    private static IEnumerable<string> Names(IEnumerable<Event> events) => events.Select(e => e.Name);

    [Fact]
    public async Task Add_StoresAllFields_AndGetByIdReturnsThem()
    {
        var repos = CreateRepositories();

        var added = await AddEventAsync(repos, "2026-12-05", "18:30", "2026-12-06", "02:15", name: "Nachtmarkt");
        var allDay = await AddEventAsync(repos, "2026-12-24", name: "Heiligabend");

        var loaded = await repos.Events.GetByIdAsync(added.EventId);
        var loadedAllDay = await repos.Events.GetByIdAsync(allDay.EventId);
        Assert.True(added.EventId > 0);
        Assert.NotEqual(added.EventId, allDay.EventId);
        Assert.Equal(
            ("Nachtmarkt", "Selbstgemachtes aus der Schülerfirma", "Aula"),
            (loaded!.Name, loaded.Description, loaded.Location));
        Assert.Equal(
            (new DateOnly(2026, 12, 5), (TimeOnly?)new TimeOnly(18, 30), (DateOnly?)new DateOnly(2026, 12, 6), (TimeOnly?)new TimeOnly(2, 15)),
            (loaded.StartDate, loaded.StartTime, loaded.EndDate, loaded.EndTime));
        Assert.Equal(
            (new DateOnly(2026, 12, 24), (TimeOnly?)null, (DateOnly?)null, (TimeOnly?)null),
            (loadedAllDay!.StartDate, loadedAllDay.StartTime, loadedAllDay.EndDate, loadedAllDay.EndTime));
        Assert.Empty(loaded.Images);
    }

    [Fact]
    public async Task GetById_OfAnUnknownEvent_IsNull()
    {
        Assert.Null(await CreateRepositories().Events.GetByIdAsync(9999));
    }

    [Fact]
    public async Task Update_ReplacesAllFields_AndKeepsTheImages()
    {
        var repos = CreateRepositories();
        var stored = await AddEventAsync(repos, "2026-12-05", "18:00", endTime: "20:00");
        var image = await AddEventImageAsync(repos, stored.EventId, sortOrder: 0, isPrimary: true);

        var updated = await repos.Events.UpdateAsync(new Event
        {
            EventId = stored.EventId,
            Name = "Sommerfest",
            Description = null,
            Location = "Schulhof",
            StartDate = new DateOnly(2027, 6, 20),
            StartTime = null,
            EndDate = new DateOnly(2027, 6, 21),
            EndTime = null,
        });

        var loaded = await repos.Events.GetByIdAsync(stored.EventId);
        Assert.True(updated);
        Assert.Equal(("Sommerfest", (string?)null, "Schulhof"), (loaded!.Name, loaded.Description, loaded.Location));
        Assert.Equal(
            (new DateOnly(2027, 6, 20), (TimeOnly?)null, (DateOnly?)new DateOnly(2027, 6, 21), (TimeOnly?)null),
            (loaded.StartDate, loaded.StartTime, loaded.EndDate, loaded.EndTime));
        Assert.Equal([image.ImageId], loaded.Images.Select(i => i.ImageId));
    }

    [Fact]
    public async Task Update_OfAnUnknownEvent_ReturnsFalse()
    {
        var repos = CreateRepositories();

        Assert.False(await repos.Events.UpdateAsync(new Event
        {
            EventId = 9999, Name = "X", Location = "Y", StartDate = new DateOnly(2026, 12, 5),
        }));
    }

    [Fact]
    public async Task Delete_RemovesTheEventWithItsImagesAndImageData_ButNotTheImagesOfOtherEvents()
    {
        var repos = CreateRepositories();
        var doomed = await AddEventAsync(repos, "2026-12-05");
        var other = await AddEventAsync(repos, "2026-12-06", name: "Adventscafé");
        var first = await AddEventImageAsync(repos, doomed.EventId, sortOrder: 0, isPrimary: true);
        var second = await AddEventImageAsync(repos, doomed.EventId, sortOrder: 1);
        var kept = await AddEventImageAsync(repos, other.EventId, sortOrder: 0);

        var deleted = await repos.Events.DeleteAsync(doomed.EventId);

        Assert.True(deleted);
        Assert.Null(await repos.Events.GetByIdAsync(doomed.EventId));
        Assert.Null(await repos.Images.GetFileAsync(first.ImageId));
        Assert.Null(await repos.Images.GetFileAsync(second.ImageId));
        Assert.NotNull(await repos.Images.GetFileAsync(kept.ImageId));
        Assert.Equal([kept.ImageId], (await repos.Events.GetByIdAsync(other.EventId))!.Images.Select(i => i.ImageId));
    }

    [Fact]
    public async Task Delete_OfAnUnknownEvent_ReturnsFalse()
    {
        Assert.False(await CreateRepositories().Events.DeleteAsync(9999));
    }

    [Fact]
    public async Task UpcomingAndPast_SplitTheEventsByTheirEnd_InBerlinLocalTime()
    {
        var repos = CreateRepositories();
        // Ended.
        await AddEventAsync(repos, "2026-12-04", name: "gestern ganztägig");
        await AddEventAsync(repos, "2026-12-05", "10:00", endTime: "18:00", name: "heute bis genau jetzt");
        await AddEventAsync(repos, "2026-12-05", "09:00", endTime: "12:00", name: "heute vormittags");
        await AddEventAsync(repos, "2026-12-01", "10:00", "2026-12-05", "12:00", name: "mehrtägig bis heute mittag");
        await AddEventAsync(repos, "2026-11-30", "10:00", "2026-12-04", "23:59", name: "mehrtägig bis gestern");
        // Not ended (running counts as upcoming).
        await AddEventAsync(repos, "2026-12-05", name: "heute ganztägig");
        await AddEventAsync(repos, "2026-12-05", "10:00", endTime: "18:01", name: "heute bis gleich");
        await AddEventAsync(repos, "2026-12-05", "17:00", name: "heute ohne Ende");
        await AddEventAsync(repos, "2026-12-01", endDate: "2026-12-05", name: "mehrtägig bis heute abend");
        await AddEventAsync(repos, "2026-12-04", "20:00", "2026-12-06", "02:00", name: "läuft gerade");
        await AddEventAsync(repos, "2026-12-24", name: "Heiligabend");

        var upcoming = await repos.Events.GetUpcomingAsync(SaturdayEvening);
        var past = await repos.Events.GetPastAsync(SaturdayEvening);

        Assert.Equal(
            ["gestern ganztägig", "heute bis genau jetzt", "heute vormittags", "mehrtägig bis gestern", "mehrtägig bis heute mittag"],
            Names(past).Order(StringComparer.Ordinal));
        Assert.Equal(
            ["Heiligabend", "heute bis gleich", "heute ganztägig", "heute ohne Ende", "läuft gerade", "mehrtägig bis heute abend"],
            Names(upcoming).Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task AnAllDayEvent_EndsAtMidnight_AfterItsLastDay()
    {
        var repos = CreateRepositories();
        await AddEventAsync(repos, "2026-12-05", name: "Basar");

        Assert.Equal(["Basar"], Names(await repos.Events.GetUpcomingAsync(At("2026-12-05", "23:59"))));
        Assert.Empty(await repos.Events.GetPastAsync(At("2026-12-05", "23:59")));
        Assert.Empty(await repos.Events.GetUpcomingAsync(At("2026-12-06", "00:00")));
        Assert.Equal(["Basar"], Names(await repos.Events.GetPastAsync(At("2026-12-06", "00:00"))));
    }

    [Fact]
    public async Task Upcoming_IsSortedByStart_WithAllDayEventsBeforeThoseWithATime_OnTheSameDay()
    {
        var repos = CreateRepositories();
        // Added out of order on purpose; on 10 December two all-day events, so the id decides between them.
        await AddEventAsync(repos, "2026-12-10", "14:00", name: "C 10. 14 Uhr");
        await AddEventAsync(repos, "2026-12-11", name: "F 11. ganztägig");
        await AddEventAsync(repos, "2026-12-10", name: "A 10. ganztägig");
        await AddEventAsync(repos, "2026-12-10", "09:00", name: "B 10. 9 Uhr");
        await AddEventAsync(repos, "2026-12-09", "20:00", name: "E 9. 20 Uhr");
        await AddEventAsync(repos, "2026-12-10", name: "D 10. ganztägig, später angelegt");

        var upcoming = await repos.Events.GetUpcomingAsync(At("2026-12-01", "12:00"));

        Assert.Equal(
            ["E 9. 20 Uhr", "A 10. ganztägig", "D 10. ganztägig, später angelegt", "B 10. 9 Uhr", "C 10. 14 Uhr", "F 11. ganztägig"],
            Names(upcoming));
    }

    [Fact]
    public async Task Past_IsSortedInExactlyTheReverseOrder_WithAllDayEventsAfterThoseWithATime_OnTheSameDay()
    {
        var repos = CreateRepositories();
        await AddEventAsync(repos, "2026-12-10", "14:00", name: "C 10. 14 Uhr");
        await AddEventAsync(repos, "2026-12-11", name: "F 11. ganztägig");
        await AddEventAsync(repos, "2026-12-10", name: "A 10. ganztägig");
        await AddEventAsync(repos, "2026-12-10", "09:00", name: "B 10. 9 Uhr");
        await AddEventAsync(repos, "2026-12-09", "20:00", name: "E 9. 20 Uhr");
        await AddEventAsync(repos, "2026-12-10", name: "D 10. ganztägig, später angelegt");

        var past = await repos.Events.GetPastAsync(At("2027-01-01", "12:00"));

        Assert.Equal(
            ["F 11. ganztägig", "C 10. 14 Uhr", "B 10. 9 Uhr", "D 10. ganztägig, später angelegt", "A 10. ganztägig", "E 9. 20 Uhr"],
            Names(past));
    }

    [Fact]
    public async Task Lists_LoadTheImagesInTheirOrder()
    {
        var repos = CreateRepositories();
        var stored = await AddEventAsync(repos, "2026-12-24");
        var second = await AddEventImageAsync(repos, stored.EventId, sortOrder: 5);
        var first = await AddEventImageAsync(repos, stored.EventId, sortOrder: 1, isPrimary: true);

        var loaded = (await repos.Events.GetUpcomingAsync(SaturdayEvening)).Single();

        Assert.Equal([first.ImageId, second.ImageId], loaded.Images.Select(i => i.ImageId));
        Assert.Equal(["Bild 1", "Bild 5"], loaded.Images.Select(i => i.Image!.Description));
        Assert.Equal([true, false], loaded.Images.Select(i => i.IsPrimary));
    }
}
