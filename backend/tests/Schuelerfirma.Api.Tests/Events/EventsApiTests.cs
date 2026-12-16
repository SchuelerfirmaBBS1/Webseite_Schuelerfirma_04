using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Schuelerfirma.Api.Application.Events;
using Schuelerfirma.Api.Contracts.Events;
using Schuelerfirma.Api.Tests.Auth;
using Schuelerfirma.Api.Tests.Integration;

namespace Schuelerfirma.Api.Tests.Events;

/// <summary>
/// The event endpoints (#14) over HTTP. The clock of the test host stands at 1 November 2026, 08:00 UTC (09:00 in
/// Berlin), so events in December are upcoming and events in October are past.
/// </summary>
public class EventsApiTests : IDisposable
{
    private readonly AuthApiFactory factory = new();

    public void Dispose() => factory.Dispose();

    private static async Task<HttpClient> LoginAsync(WebApplicationFactory<Program> host, string username, string password)
    {
        var client = host.CreateHttpsClient();
        Assert.Equal(HttpStatusCode.NoContent, (await AuthApiFactory.LoginAsync(client, username, password)).StatusCode);
        return client;
    }

    private Task<HttpClient> AdminAsync() => LoginAsync(factory, AuthApiFactory.AdminUsername, AuthApiFactory.AdminPassword);

    private async Task<HttpClient> MemberAsync()
    {
        await factory.AddUserAsync("member");
        return await LoginAsync(factory, "member", AuthApiFactory.MemberPassword);
    }

    private static async Task<JsonElement> JsonAsync(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>();

    private static object Body(
        string name = "Weihnachtsbasar",
        string startDate = "2026-12-05",
        string? startTime = "18:00",
        string? endDate = null,
        string? endTime = "21:30") =>
        new { name, description = "Selbstgemachtes", location = "Aula", startDate, startTime, endDate, endTime };

    private static async Task<int> CreateAsync(HttpClient client, object body)
    {
        var response = await client.PostAsJsonAsync("/api/admin/events", body);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await JsonAsync(response)).GetProperty("eventId").GetInt32();
    }

    private static IEnumerable<string> Names(JsonElement list) =>
        list.EnumerateArray().Select(e => e.GetProperty("name").GetString()!);

    // ---- acceptance criteria of the roles ----

    [Fact]
    public async Task AnonymousVisitors_MayReadEvents_ButNotCreateThem()
    {
        var admin = await AdminAsync();
        var id = await CreateAsync(admin, Body());
        var anonymous = factory.CreateHttpsClient();

        Assert.Equal(HttpStatusCode.OK, (await anonymous.GetAsync("/api/public/events")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await anonymous.GetAsync($"/api/public/events/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.PostAsJsonAsync("/api/admin/events", Body())).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.PutAsJsonAsync($"/api/admin/events/{id}", Body())).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.DeleteAsync($"/api/admin/events/{id}")).StatusCode);
    }

    [Fact]
    public async Task RoleUser_MayCreateAndChangeEvents_ButNotDeleteThem()
    {
        var member = await MemberAsync();

        var created = await member.PostAsJsonAsync("/api/admin/events", Body());
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = (await JsonAsync(created)).GetProperty("eventId").GetInt32();

        // The event is public at once: Location points to the public event, which visitors can open without login.
        var location = created.Headers.Location!;
        Assert.Equal($"/api/public/events/{id}", location.IsAbsoluteUri ? location.AbsolutePath : location.OriginalString);
        Assert.Equal(HttpStatusCode.OK, (await factory.CreateHttpsClient().GetAsync(location)).StatusCode);

        var updated = await member.PutAsJsonAsync($"/api/admin/events/{id}", Body(name: "Weihnachtsbasar 2026"));
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        Assert.Equal("Weihnachtsbasar 2026", (await JsonAsync(updated)).GetProperty("name").GetString());

        Assert.Equal(HttpStatusCode.Forbidden, (await member.DeleteAsync($"/api/admin/events/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await factory.CreateHttpsClient().GetAsync($"/api/public/events/{id}")).StatusCode);
    }

    [Fact]
    public async Task Admin_MayDeleteEvents()
    {
        var admin = await AdminAsync();
        var id = await CreateAsync(admin, Body());

        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/admin/events/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await factory.CreateHttpsClient().GetAsync($"/api/public/events/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.DeleteAsync($"/api/admin/events/{id}")).StatusCode);
    }

    // ---- format ----

    [Fact]
    public async Task DatesAndTimes_AreSentAndReturnedAsDateAndHoursMinutes()
    {
        var admin = await AdminAsync();
        var created = await admin.PostAsJsonAsync("/api/admin/events", Body(endDate: "2026-12-06", endTime: "01:30"));
        var id = (await JsonAsync(created)).GetProperty("eventId").GetInt32();

        var json = await JsonAsync(await factory.CreateHttpsClient().GetAsync($"/api/public/events/{id}"));

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal(
            ("2026-12-05", "18:00", "2026-12-06", "01:30"),
            (json.GetProperty("startDate").GetString(), json.GetProperty("startTime").GetString(),
             json.GetProperty("endDate").GetString(), json.GetProperty("endTime").GetString()));
        Assert.Equal(
            (id, "Weihnachtsbasar", "Selbstgemachtes", "Aula"),
            (json.GetProperty("id").GetInt32(), json.GetProperty("name").GetString(),
             json.GetProperty("description").GetString(), json.GetProperty("location").GetString()));
    }

    [Fact]
    public async Task AnAllDayEvent_HasNullTimes()
    {
        var admin = await AdminAsync();
        var id = await CreateAsync(admin, Body(startTime: null, endTime: null));

        var json = await JsonAsync(await factory.CreateHttpsClient().GetAsync($"/api/public/events/{id}"));

        Assert.Equal(JsonValueKind.Null, json.GetProperty("startTime").ValueKind);
        Assert.Equal(JsonValueKind.Null, json.GetProperty("endDate").ValueKind);
        Assert.Equal(JsonValueKind.Null, json.GetProperty("endTime").ValueKind);
    }

    [Theory]
    [InlineData("18:00:00")]
    [InlineData("6 Uhr")]
    [InlineData("25:00")]
    [InlineData("18.00")]
    public async Task ATimeInAnotherFormat_IsRejected(string startTime)
    {
        var admin = await AdminAsync();

        var response = await admin.PostAsJsonAsync("/api/admin/events", Body(startTime: startTime));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var messages = (await JsonAsync(response)).GetProperty("errors").EnumerateObject()
            .SelectMany(field => field.Value.EnumerateArray().Select(message => message.GetString()));
        Assert.Contains(HourMinuteJsonConverter.InvalidFormatMessage, messages);
    }

    [Fact]
    public async Task AnEndBeforeTheStart_IsRejectedAtTheField()
    {
        var admin = await AdminAsync();

        var response = await admin.PostAsJsonAsync("/api/admin/events", Body(startTime: "18:00", endTime: "17:00"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await JsonAsync(response)).GetProperty("errors");
        Assert.Equal(EventRules.EndTimeBeforeStartMessage, errors.GetProperty("EndTime")[0].GetString());
    }

    [Fact]
    public async Task MissingRequiredFields_AreRejected()
    {
        var admin = await AdminAsync();

        var response = await admin.PostAsJsonAsync("/api/admin/events", new { description = "x" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await JsonAsync(response)).GetProperty("errors");
        Assert.True(errors.TryGetProperty("Name", out _));
        Assert.True(errors.TryGetProperty("Location", out _));
        Assert.True(errors.TryGetProperty("StartDate", out _));
    }

    [Fact]
    public async Task ADescriptionOfMaximumLength_WithSpacesAtTheEdges_IsAccepted_AndStoredTrimmed()
    {
        var admin = await AdminAsync();
        var description = new string('a', 4000);

        var response = await admin.PostAsJsonAsync(
            "/api/admin/events",
            new { name = "Basar", description = "  " + description + "  ", location = "Aula", startDate = "2026-12-05" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(description, (await JsonAsync(response)).GetProperty("description").GetString());
    }

    [Fact]
    public async Task ADescriptionLongerThanTheMaximum_AfterTrimming_IsRejectedAtTheField()
    {
        var admin = await AdminAsync();

        var response = await admin.PostAsJsonAsync(
            "/api/admin/events",
            new { name = "Basar", description = " " + new string('a', 4001) + " ", location = "Aula", startDate = "2026-12-05" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await JsonAsync(response)).GetProperty("errors").TryGetProperty("Description", out _));
    }

    // ---- lists ----

    [Fact]
    public async Task TheList_ShowsUpcomingEventsByDefault_AndPastEventsWithModePast()
    {
        var admin = await AdminAsync();
        await CreateAsync(admin, Body(name: "Adventsbasar", startDate: "2026-12-05"));
        await CreateAsync(admin, Body(name: "Herbstfest", startDate: "2026-10-10"));
        await CreateAsync(admin, Body(name: "Laternenumzug", startDate: "2026-11-01", startTime: null, endTime: null));
        await CreateAsync(admin, Body(name: "Sommerfest", startDate: "2026-06-20"));
        var anonymous = factory.CreateHttpsClient();

        var byDefault = await JsonAsync(await anonymous.GetAsync("/api/public/events"));
        var upcoming = await JsonAsync(await anonymous.GetAsync("/api/public/events?mode=upcoming"));
        var past = await JsonAsync(await anonymous.GetAsync("/api/public/events?mode=PAST"));

        // Laternenumzug is all-day today (1 November in Berlin), so it has not ended.
        Assert.Equal(["Laternenumzug", "Adventsbasar"], Names(byDefault));
        Assert.Equal(["Laternenumzug", "Adventsbasar"], Names(upcoming));
        Assert.Equal(["Herbstfest", "Sommerfest"], Names(past));
    }

    [Fact]
    public async Task AnUnknownMode_IsRejected()
    {
        var response = await factory.CreateHttpsClient().GetAsync("/api/public/events?mode=all");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await JsonAsync(response)).GetProperty("errors").TryGetProperty("mode", out _));
    }

    [Fact]
    public async Task TheListIsNotPaged()
    {
        var admin = await AdminAsync();
        for (var day = 1; day <= 30; day++)
        {
            await CreateAsync(admin, Body(name: $"Termin {day}", startDate: $"2026-12-{day:00}"));
        }

        var list = await JsonAsync(await factory.CreateHttpsClient().GetAsync("/api/public/events"));

        Assert.Equal(30, list.GetArrayLength());
    }

    // ---- single event ----

    [Fact]
    public async Task AnUnknownEvent_IsNotFound()
    {
        var admin = await AdminAsync();

        Assert.Equal(HttpStatusCode.NotFound, (await factory.CreateHttpsClient().GetAsync("/api/public/events/9999")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync("/api/admin/events/9999")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PutAsJsonAsync("/api/admin/events/9999", Body())).StatusCode);
    }

    [Fact]
    public async Task TheAdminArea_GetsASingleEvent_WithoutCaching()
    {
        var member = await MemberAsync();
        var id = await CreateAsync(member, Body());

        var response = await member.GetAsync($"/api/admin/events/{id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(id, (await JsonAsync(response)).GetProperty("eventId").GetInt32());
        Assert.Contains("no-store", response.Headers.CacheControl?.ToString());
    }

    [Fact]
    public async Task ThePublicResponse_HasNoInternalFields()
    {
        var admin = await AdminAsync();
        var id = await CreateAsync(admin, Body());

        var json = await JsonAsync(await factory.CreateHttpsClient().GetAsync($"/api/public/events/{id}"));

        Assert.Equal(
            ["description", "endDate", "endTime", "id", "images", "location", "name", "startDate", "startTime"],
            json.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal));
    }
}
