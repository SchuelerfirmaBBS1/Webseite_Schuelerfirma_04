using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Schuelerfirma.Api.Application.Abstractions;
using Schuelerfirma.Api.Domain;
using Schuelerfirma.Api.Tests.Auth;
using Schuelerfirma.Api.Tests.Http;
using Schuelerfirma.Api.Tests.Integration;

namespace Schuelerfirma.Api.Tests.ContactRequests;

/// <summary>The contact form for visitors and the contact requests in the admin area (#15).</summary>
public sealed class ContactRequestsApiTests : IDisposable
{
    private const string FormPath = "/api/public/contact-requests";
    private const string AdminPath = "/api/admin/contact-requests";

    private readonly AuthApiFactory factory = new();

    public void Dispose() => factory.Dispose();

    private IContactRequestRepository Requests => factory.Services.GetRequiredService<IContactRequestRepository>();

    private IContactRequestEmailRepository Emails => factory.Services.GetRequiredService<IContactRequestEmailRepository>();

    private static object Form(
        string firstName = "Erika",
        string lastName = "Mustermann",
        string email = "erika@example.test",
        string subject = "Frage zum Kiosk",
        string message = "Habt ihr morgen geöffnet?\nViele Grüße",
        string? website = null) =>
        new { firstName, lastName, email, subject, message, website };

    private Task<HttpResponseMessage> SubmitAsync(object form) => factory.CreateHttpsClient().PostAsJsonAsync(FormPath, form);

    private async Task<int> SubmitStoredAsync(string subject = "Frage zum Kiosk")
    {
        Assert.Equal(HttpStatusCode.Accepted, (await SubmitAsync(Form(subject: subject))).StatusCode);
        return Assert.Single((await Requests.ListAsync(null, 0, 1)).Items).ContactRequestId;
    }

    private async Task<HttpClient> AdminAsync()
    {
        var client = factory.CreateHttpsClient();
        Assert.Equal(
            HttpStatusCode.NoContent,
            (await AuthApiFactory.LoginAsync(client, AuthApiFactory.AdminUsername, AuthApiFactory.AdminPassword)).StatusCode);
        return client;
    }

    private static async Task<JsonElement> JsonAsync(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>();

    private static async Task<Dictionary<string, string[]>> ErrorsAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        return (await JsonAsync(response)).GetProperty("errors").Deserialize<Dictionary<string, string[]>>()!;
    }

    // ---- public contact form ----

    [Fact]
    public async Task AVisitor_CanSendTheForm_WithoutLogin_AndGetsA202WithoutContent()
    {
        var response = await SubmitAsync(Form());

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Empty(await response.Content.ReadAsByteArrayAsync());
        var stored = Assert.Single((await Requests.ListAsync(null, 0, 10)).Items);
        Assert.Equal(
            ("Erika", "Mustermann", "erika@example.test", "Frage zum Kiosk", "Habt ihr morgen geöffnet?\nViele Grüße"),
            (stored.FirstName, stored.LastName, stored.Email, stored.Subject, stored.Message));
        Assert.Equal(ContactRequestStatus.New, stored.Status);
        Assert.Equal(factory.Time.GetUtcNow().UtcDateTime, stored.CreatedAt);
        // The mail state exists; the background delivery may already have tried it (no contact address in this test).
        Assert.NotNull(await Emails.GetAsync(stored.ContactRequestId));
    }

    [Fact]
    public async Task TheServer_SetsTimeAndStatus_AndIgnoresSuchFieldsFromTheClient()
    {
        var response = await SubmitAsync(new
        {
            firstName = "Erika",
            lastName = "Mustermann",
            email = "erika@example.test",
            subject = "Frage",
            message = "Text",
            contactRequestId = 4711,
            createdAt = "2000-01-01T00:00:00Z",
            status = "Done",
        });

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        var stored = Assert.Single((await Requests.ListAsync(null, 0, 10)).Items);
        Assert.NotEqual(4711, stored.ContactRequestId);
        Assert.Equal(factory.Time.GetUtcNow().UtcDateTime, stored.CreatedAt);
        Assert.Equal(ContactRequestStatus.New, stored.Status);
    }

    [Fact]
    public async Task AFilledHoneypot_IsAnsweredLikeSuccess_ButNothingIsStored()
    {
        var response = await SubmitAsync(Form(website: "https://spam.example"));

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Empty(await response.Content.ReadAsByteArrayAsync());
        Assert.Equal(0, (await Requests.ListAsync(null, 0, 10)).TotalCount);
        Assert.Empty(await Emails.ListAsync());
    }

    [Fact]
    public async Task InvalidFields_AreAnswered400_WithAGermanMessageAtEachField()
    {
        var response = await SubmitAsync(new { firstName = "", lastName = "Muster\nmann", email = "kaputt", message = "Text" });

        var errors = await ErrorsAsync(response);
        Assert.Equal(["Bitte einen Vornamen angeben."], errors["FirstName"]);
        Assert.Equal(["Der Nachname darf keine Zeilenumbrüche oder Steuerzeichen enthalten."], errors["LastName"]);
        Assert.Equal(["Die E-Mail-Adresse ist ungültig."], errors["Email"]);
        Assert.Equal(["Bitte einen Betreff angeben."], errors["Subject"]);
        Assert.False(errors.ContainsKey("Message"));
        Assert.Equal(0, (await Requests.ListAsync(null, 0, 10)).TotalCount);
    }

    [Fact]
    public async Task WithoutCsrfToken_TheFormIsRejected_AndNothingIsStored()
    {
        var response = await factory.CreateHttpsClient(sendCsrfToken: false).PostAsJsonAsync(FormPath, Form());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0, (await Requests.ListAsync(null, 0, 10)).TotalCount);
    }

    [Fact]
    public async Task ThereIsNoPublicWayToReadRequests()
    {
        var id = await SubmitStoredAsync();
        var visitor = factory.CreateHttpsClient();

        foreach (var path in new[] { FormPath, $"{FormPath}/{id}" })
        {
            var response = await visitor.GetAsync(path);
            Assert.False(response.IsSuccessStatusCode, $"{path}: {response.StatusCode}");
            Assert.DoesNotContain("Erika", await response.Content.ReadAsStringAsync());
        }
    }

    [Fact]
    public async Task TheLog_NamesOnlyTheId_NeverWhatTheVisitorEntered()
    {
        var id = await SubmitStoredAsync();
        await SubmitAsync(Form(email: "kaputt@"));

        Assert.Contains($"Received contact request {id}", factory.Logs.AllText);
        foreach (var personal in new[] { "Erika", "Mustermann", "erika@example.test", "Kiosk", "geöffnet", "kaputt@" })
        {
            Assert.DoesNotContain(personal, factory.Logs.AllText, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public async Task TooManyRequestsFromOneIp_AreAnswered429()
    {
        using var limited = new RateLimitApiFactory();
        var client = limited.CreateHttpsClient();

        async Task<HttpStatusCode> SubmitFromAsync(string ip)
        {
            var request = new HttpRequestMessage(HttpMethod.Post, FormPath) { Content = JsonContent.Create(Form()) };
            request.Headers.Add(TestRemoteIpStartupFilter.Header, ip);
            return (await client.SendAsync(request)).StatusCode;
        }

        for (var i = 0; i < RateLimitApiFactory.ContactLimit; i++)
        {
            Assert.Equal(HttpStatusCode.Accepted, await SubmitFromAsync("203.0.113.70"));
        }

        Assert.Equal(HttpStatusCode.TooManyRequests, await SubmitFromAsync("203.0.113.70"));
        Assert.Equal(HttpStatusCode.Accepted, await SubmitFromAsync("203.0.113.71"));
    }

    // ---- access to the admin area ----

    [Theory]
    [InlineData("GET", AdminPath)]
    [InlineData("GET", AdminPath + "/1")]
    [InlineData("PUT", AdminPath + "/1/status")]
    [InlineData("DELETE", AdminPath + "/1")]
    public async Task TheRoleUser_GetsA403_AndAnonymousClientsA401(string method, string path)
    {
        var id = await SubmitStoredAsync();
        path = path.Replace("/1", $"/{id}");
        await factory.AddUserAsync("member");
        var member = factory.CreateHttpsClient();
        Assert.Equal(HttpStatusCode.NoContent, (await AuthApiFactory.LoginAsync(member, "member", AuthApiFactory.MemberPassword)).StatusCode);

        HttpRequestMessage Request() => new(new HttpMethod(method), path) { Content = JsonContent.Create(new { status = "Done" }) };

        Assert.Equal(HttpStatusCode.Forbidden, (await member.SendAsync(Request())).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateHttpsClient().SendAsync(Request())).StatusCode);
        var stored = await Requests.GetByIdAsync(id);
        Assert.Equal(ContactRequestStatus.New, stored?.Status);
    }

    // ---- list ----

    [Fact]
    public async Task TheList_ShowsTheNewestFirst_InPages_WithoutTheMessage()
    {
        var ids = new List<int>();
        for (var i = 0; i < 3; i++)
        {
            ids.Add(await SubmitStoredAsync($"Frage {i}"));
            factory.Time.Advance(TimeSpan.FromMinutes(1));
        }

        var admin = await AdminAsync();
        var first = await JsonAsync(await admin.GetAsync($"{AdminPath}?page=1&pageSize=2"));
        var second = await JsonAsync(await admin.GetAsync($"{AdminPath}?page=2&pageSize=2"));

        Assert.Equal((1, 2, 3), (first.GetProperty("page").GetInt32(), first.GetProperty("pageSize").GetInt32(), first.GetProperty("totalCount").GetInt32()));
        Assert.Equal([ids[2], ids[1]], first.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("contactRequestId").GetInt32()));
        Assert.Equal([ids[0]], second.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("contactRequestId").GetInt32()));

        var item = first.GetProperty("items")[0];
        Assert.Equal("Erika", item.GetProperty("firstName").GetString());
        Assert.Equal("Mustermann", item.GetProperty("lastName").GetString());
        Assert.Equal("erika@example.test", item.GetProperty("email").GetString());
        Assert.Equal("Frage 2", item.GetProperty("subject").GetString());
        Assert.Equal("New", item.GetProperty("status").GetString());
        Assert.False(item.TryGetProperty("message", out _));
    }

    [Fact]
    public async Task TheList_UsesPage1With20Requests_WhenNothingIsGiven()
    {
        await SubmitStoredAsync();

        var page = await JsonAsync(await (await AdminAsync()).GetAsync(AdminPath));

        Assert.Equal((1, 20, 1), (page.GetProperty("page").GetInt32(), page.GetProperty("pageSize").GetInt32(), page.GetProperty("totalCount").GetInt32()));
    }

    [Fact]
    public async Task TheList_CanBeFilteredByStatus()
    {
        await SubmitStoredAsync();
        var done = await SubmitStoredAsync();
        await Requests.UpdateStatusAsync(done, ContactRequestStatus.Done);

        var page = await JsonAsync(await (await AdminAsync()).GetAsync($"{AdminPath}?status=Done"));

        Assert.Equal(1, page.GetProperty("totalCount").GetInt32());
        Assert.Equal(done, page.GetProperty("items")[0].GetProperty("contactRequestId").GetInt32());
    }

    [Theory]
    [InlineData("?status=Archived", "status")]
    [InlineData("?status=1", "status")]
    [InlineData("?page=0", "page")]
    [InlineData("?pageSize=0", "pageSize")]
    [InlineData("?pageSize=101", "pageSize")]
    [InlineData("?page=100001", "page")]
    public async Task TheList_RejectsInvalidParameters(string query, string field)
    {
        var errors = await ErrorsAsync(await (await AdminAsync()).GetAsync(AdminPath + query));

        Assert.True(errors.ContainsKey(field), string.Join(", ", errors.Keys));
    }

    // ---- details ----

    [Fact]
    public async Task TheDetails_ContainTheMessage()
    {
        var id = await SubmitStoredAsync();

        var request = await JsonAsync(await (await AdminAsync()).GetAsync($"{AdminPath}/{id}"));

        Assert.Equal(id, request.GetProperty("contactRequestId").GetInt32());
        Assert.Equal("Habt ihr morgen geöffnet?\nViele Grüße", request.GetProperty("message").GetString());
        Assert.Equal("New", request.GetProperty("status").GetString());
        Assert.Equal(factory.Time.GetUtcNow().UtcDateTime, request.GetProperty("createdAt").GetDateTime().ToUniversalTime());
    }

    [Fact]
    public async Task TheDetails_OfAnUnknownRequest_Are404()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await (await AdminAsync()).GetAsync($"{AdminPath}/9999")).StatusCode);
    }

    // ---- status ----

    [Fact]
    public async Task TheStatus_CanBeChanged_WithALogEntry()
    {
        var id = await SubmitStoredAsync();
        var admin = await AdminAsync();

        var response = await admin.PutAsJsonAsync($"{AdminPath}/{id}/status", new { status = "InProgress" });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(ContactRequestStatus.InProgress, (await Requests.GetByIdAsync(id))?.Status);
        var adminId = (await factory.Users.GetByUsernameAsync(AuthApiFactory.AdminUsername))!.UserId;
        Assert.Contains($"User {adminId} set contact request {id} to InProgress", factory.Logs.AllText);
    }

    [Theory]
    [InlineData("{\"status\":\"Archived\"}")]
    [InlineData("{\"status\":\"done\"}")]
    [InlineData("{\"status\":\"1\"}")]
    [InlineData("{\"status\":null}")]
    [InlineData("{}")]
    public async Task AnUnknownStatus_IsRejected(string body)
    {
        var id = await SubmitStoredAsync();

        var response = await (await AdminAsync()).PutAsync(
            $"{AdminPath}/{id}/status", new StringContent(body, System.Text.Encoding.UTF8, "application/json"));

        var errors = await ErrorsAsync(response);
        Assert.Equal(["Erlaubt sind New, InProgress und Done."], errors["Status"]);
        Assert.Equal(ContactRequestStatus.New, (await Requests.GetByIdAsync(id))?.Status);
    }

    [Fact]
    public async Task TheStatus_OfAnUnknownRequest_Is404()
    {
        var response = await (await AdminAsync()).PutAsJsonAsync($"{AdminPath}/9999/status", new { status = "Done" });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // ---- delete ----

    [Fact]
    public async Task Deleting_RemovesTheRequestAndItsMailState_WithALogEntry()
    {
        var id = await SubmitStoredAsync();
        var other = await SubmitStoredAsync();
        var admin = await AdminAsync();

        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"{AdminPath}/{id}")).StatusCode);

        Assert.Null(await Requests.GetByIdAsync(id));
        Assert.Null(await Emails.GetAsync(id));
        Assert.NotNull(await Requests.GetByIdAsync(other));
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"{AdminPath}/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.DeleteAsync($"{AdminPath}/{id}")).StatusCode);
        Assert.Contains($"deleted contact request {id}", factory.Logs.AllText);
    }
}
