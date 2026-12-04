using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Schuelerfirma.Api.Application.Abstractions;
using Schuelerfirma.Api.Application.ContactRequests;
using Schuelerfirma.Api.Application.Email;
using Schuelerfirma.Api.Domain;
using Schuelerfirma.Api.Infrastructure.Email;
using Schuelerfirma.Api.Tests.Auth;
using Schuelerfirma.Api.Tests.Integration;

namespace Schuelerfirma.Api.Tests.ContactRequests;

/// <summary>Test host whose mail server is a <see cref="CollectingEmailSender"/>; the real background delivery runs.</summary>
public sealed class EmailApiFactory : AuthApiFactory
{
    public CollectingEmailSender Mails { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
            new Dictionary<string, string?> { ["Email:Outbox:MaxAttempts"] = "1" }));
        builder.ConfigureServices(services => services.AddSingleton<IEmailSender>(Mails));
    }

    /// <summary>Submits a contact request the way the public endpoint of #15 will.</summary>
    public async Task<int> SubmitAsync(string email = "erika@example.test")
    {
        using var scope = Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<ContactRequestService>()
            .SubmitAsync(new ContactRequestInput("Erika", "Mustermann", email, "Frage zum Kiosk", "Habt ihr morgen geöffnet?"));
    }

    public IContactRequestEmailRepository Emails => Services.GetRequiredService<IContactRequestEmailRepository>();

    /// <summary>Waits (real time) until the background delivery has brought the mail into <paramref name="status"/>.</summary>
    public async Task<ContactRequestEmail> WaitForStatusAsync(int id, ContactRequestEmailStatus status)
    {
        var until = DateTime.UtcNow.AddSeconds(10);
        while (true)
        {
            var mail = await Emails.GetAsync(id);
            if (mail?.Status == status || DateTime.UtcNow > until)
            {
                Assert.Equal(status, mail?.Status);
                return mail!;
            }

            await Task.Delay(20);
        }
    }
}

public sealed class ContactRequestEmailApiTests : IDisposable
{
    private const string ContactEmail = "info@schuelerfirma.example";

    private readonly EmailApiFactory factory = new();

    public void Dispose() => factory.Dispose();

    private async Task<HttpClient> LoginAsync(string username, string password)
    {
        var client = factory.CreateHttpsClient();
        Assert.Equal(HttpStatusCode.NoContent, (await AuthApiFactory.LoginAsync(client, username, password)).StatusCode);
        return client;
    }

    private Task<HttpClient> AdminAsync() => LoginAsync(AuthApiFactory.AdminUsername, AuthApiFactory.AdminPassword);

    private static async Task<JsonElement> JsonAsync(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>();

    private static async Task SetContactEmailAsync(HttpClient admin, string address) =>
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync("/api/admin/settings", new { contactEmail = address })).StatusCode);

    // ---- access ----

    [Theory]
    [InlineData("GET", "/api/admin/settings")]
    [InlineData("PUT", "/api/admin/settings")]
    [InlineData("GET", "/api/admin/contact-request-emails")]
    [InlineData("POST", "/api/admin/contact-request-emails/retry-failed")]
    [InlineData("POST", "/api/admin/contact-requests/1/email")]
    [InlineData("POST", "/api/admin/personal-data/erase")]
    public async Task TheRoleUser_GetsA403_AndAnonymousClientsA401(string method, string path)
    {
        await factory.AddUserAsync("member");
        var member = await LoginAsync("member", AuthApiFactory.MemberPassword);

        HttpRequestMessage Request() => new(new HttpMethod(method), path)
        {
            Content = JsonContent.Create(new { contactEmail = ContactEmail, email = "erika@example.test" }),
        };
        var asMember = await member.SendAsync(Request());
        var anonymous = await factory.CreateHttpsClient().SendAsync(Request());

        Assert.Equal(HttpStatusCode.Forbidden, asMember.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
    }

    // ---- settings ----

    [Fact]
    public async Task Settings_StartWithoutContactAddress_AndCanBeChanged_WithALogEntry()
    {
        var admin = await AdminAsync();

        var before = await JsonAsync(await admin.GetAsync("/api/admin/settings"));
        await SetContactEmailAsync(admin, "alt@schuelerfirma.example");
        var put = await admin.PutAsJsonAsync("/api/admin/settings", new { contactEmail = ContactEmail });
        var after = await JsonAsync(await admin.GetAsync("/api/admin/settings"));

        Assert.Equal(JsonValueKind.Null, before.GetProperty("contactEmail").ValueKind);
        Assert.Equal(HttpStatusCode.OK, put.StatusCode);
        Assert.Equal(ContactEmail, (await JsonAsync(put)).GetProperty("contactEmail").GetString());
        Assert.Equal(ContactEmail, after.GetProperty("contactEmail").GetString());
        var adminId = (await factory.Users.GetByUsernameAsync(AuthApiFactory.AdminUsername))!.UserId;
        Assert.Contains(factory.Logs.Entries, e => e.Level == LogLevel.Information
            && e.Message == $"User {adminId} changed the contact e-mail address from alt@schuelerfirma.example to {ContactEmail}");
    }

    [Theory]
    [InlineData("keine-adresse")]
    [InlineData("Info <info@schuelerfirma.example>")]
    [InlineData("info@schuelerfirma.example\r\nBcc: x@example.test")]
    [InlineData("")]
    public async Task Settings_RejectAnInvalidAddress(string address)
    {
        var admin = await AdminAsync();

        var response = await admin.PutAsJsonAsync("/api/admin/settings", new { contactEmail = address });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(JsonValueKind.Null, (await JsonAsync(await admin.GetAsync("/api/admin/settings"))).GetProperty("contactEmail").ValueKind);
    }

    // ---- delivery and sending again ----

    [Fact]
    public async Task ANewRequest_SendsExactlyOneMail_InTheBackground()
    {
        await SetContactEmailAsync(await AdminAsync(), ContactEmail);

        var id = await factory.SubmitAsync();
        await factory.WaitForStatusAsync(id, ContactRequestEmailStatus.Sent);

        var mail = Assert.Single(factory.Mails.Sent);
        Assert.Equal((ContactEmail, "erika@example.test"), (mail.To, mail.ReplyTo));
    }

    [Fact]
    public async Task UnreachableMailServer_DoesNotReachTheSubmitter_AndTheErrorIsLogged()
    {
        await SetContactEmailAsync(await AdminAsync(), ContactEmail);
        factory.Mails.Failure = new TimeoutException("Mailserver nicht erreichbar");

        var id = await factory.SubmitAsync(); // returns normally: the visitor would get 202

        var state = await factory.WaitForStatusAsync(id, ContactRequestEmailStatus.Failed);
        Assert.Equal("TimeoutException: Mailserver nicht erreichbar", state.LastError);
        Assert.Contains(factory.Logs.Entries, e => e.Level == LogLevel.Error && e.Message.Contains($"contact request {id} failed"));
    }

    [Fact]
    public async Task FailedMails_AreListed_AndRetryFailedSendsThemToTheNewAddress()
    {
        var admin = await AdminAsync();
        var first = await factory.SubmitAsync("a@example.test");
        var second = await factory.SubmitAsync("b@example.test");
        await factory.WaitForStatusAsync(first, ContactRequestEmailStatus.Failed); // no contact address yet
        await factory.WaitForStatusAsync(second, ContactRequestEmailStatus.Failed);

        var failed = await JsonAsync(await admin.GetAsync("/api/admin/contact-request-emails?status=Failed"));
        await SetContactEmailAsync(admin, ContactEmail);
        var retry = await admin.PostAsync("/api/admin/contact-request-emails/retry-failed", null);

        Assert.Equal([first, second], failed.EnumerateArray().Select(e => e.GetProperty("contactRequestId").GetInt32()));
        Assert.All(failed.EnumerateArray(), e =>
        {
            Assert.Equal("Failed", e.GetProperty("status").GetString());
            Assert.Equal(ContactRequestEmailDispatcher.NoContactEmailError, e.GetProperty("lastError").GetString());
        });
        Assert.DoesNotContain("example.test", failed.GetRawText()); // no personal data in the list
        Assert.Equal(HttpStatusCode.OK, retry.StatusCode);
        Assert.Equal(2, (await JsonAsync(retry)).GetProperty("requeued").GetInt32());
        await factory.WaitForStatusAsync(first, ContactRequestEmailStatus.Sent);
        await factory.WaitForStatusAsync(second, ContactRequestEmailStatus.Sent);
        Assert.All(factory.Mails.Sent, m => Assert.Equal(ContactEmail, m.To));
        Assert.Equal(2, factory.Mails.Sent.Count);
    }

    [Fact]
    public async Task ASentMail_CanBeSentAgain()
    {
        var admin = await AdminAsync();
        await SetContactEmailAsync(admin, ContactEmail);
        var id = await factory.SubmitAsync();
        await factory.WaitForStatusAsync(id, ContactRequestEmailStatus.Sent);

        var response = await admin.PostAsync($"/api/admin/contact-requests/{id}/email", null);

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        await factory.WaitForStatusAsync(id, ContactRequestEmailStatus.Sent);
        var until = DateTime.UtcNow.AddSeconds(10);
        while (factory.Mails.Sent.Count < 2 && DateTime.UtcNow < until)
        {
            await Task.Delay(20);
        }

        Assert.Equal(2, factory.Mails.Sent.Count);
    }

    [Fact]
    public async Task SendingAgain_AnswersA404ForUnknownRequests_AndA409WhileTheMailIsPending()
    {
        var admin = await AdminAsync();
        await SetContactEmailAsync(admin, ContactEmail);
        var id = await factory.SubmitAsync();
        await factory.WaitForStatusAsync(id, ContactRequestEmailStatus.Sent);

        // Make the mail pending without the delivery picking it up: due only in the (fake) future.
        await factory.Emails.RequeueAsync(id, factory.Time.GetUtcNow().UtcDateTime.AddYears(1));

        var unknown = await admin.PostAsync("/api/admin/contact-requests/9999/email", null);
        var pending = await admin.PostAsync($"/api/admin/contact-requests/{id}/email", null);

        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, pending.StatusCode);
    }

    [Fact]
    public async Task TheList_RejectsAnUnknownStatus()
    {
        var response = await (await AdminAsync()).GetAsync("/api/admin/contact-request-emails?status=Unbekannt");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // ---- right to erasure ----

    [Fact]
    public async Task Erase_DeletesAllRequestsOfTheAddress_IgnoringCase_AndLogsNoAddress()
    {
        var admin = await AdminAsync();
        var first = await factory.SubmitAsync("Erika@Example.test");
        var second = await factory.SubmitAsync("erika@example.test");
        var other = await factory.SubmitAsync("max@example.test");

        var response = await admin.PostAsJsonAsync("/api/admin/personal-data/erase", new { email = " ERIKA@example.test " });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(2, (await JsonAsync(response)).GetProperty("deletedContactRequests").GetInt32());
        var requests = factory.Services.GetRequiredService<IContactRequestRepository>();
        Assert.Null(await requests.GetByIdAsync(first));
        Assert.Null(await requests.GetByIdAsync(second));
        Assert.Null(await factory.Emails.GetAsync(first));
        Assert.NotNull(await requests.GetByIdAsync(other));
        Assert.DoesNotContain("erika@", factory.Logs.AllText, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(factory.Logs.Entries, e => e.Message.Contains("erased the personal data of one e-mail address: 2 contact request(s)"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Erase_RequiresAnAddress(string email)
    {
        var response = await (await AdminAsync()).PostAsJsonAsync("/api/admin/personal-data/erase", new { email });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
