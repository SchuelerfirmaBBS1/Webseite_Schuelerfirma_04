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

    /// <summary>Submits a contact request through the public contact form, as a visitor, and returns its id.</summary>
    public async Task<int> SubmitAsync(string email = "erika@example.test")
    {
        var response = await this.CreateHttpsClient().PostAsJsonAsync("/api/public/contact-requests", new
        {
            firstName = "Erika",
            lastName = "Mustermann",
            email,
            subject = "Frage zum Kiosk",
            message = "Habt ihr morgen geöffnet?",
        });
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);

        // The answer carries no id: the newest stored request is this one (the tests submit one after the other).
        var newest = await Services.GetRequiredService<IContactRequestRepository>().ListAsync(null, 0, 1);
        return Assert.Single(newest.Items).ContactRequestId;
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
    [InlineData("info.@schuelerfirma.example")] // accepted by System.Net.Mail, but not by the mail delivery (MimeKit)
    [InlineData("info@schuelerfirma.example.")]
    public async Task Settings_RejectAnInvalidAddress(string address)
    {
        var admin = await AdminAsync();

        var response = await admin.PutAsJsonAsync("/api/admin/settings", new { contactEmail = address });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(JsonValueKind.Null, (await JsonAsync(await admin.GetAsync("/api/admin/settings"))).GetProperty("contactEmail").ValueKind);
    }

    [Theory]
    [InlineData("info@schülerfirma.example")]
    [InlineData("a+kontakt@schuelerfirma.example")]
    public async Task Settings_AcceptUnusualButDeliverableAddresses_AndMailsReachThem(string address)
    {
        var admin = await AdminAsync();

        await SetContactEmailAsync(admin, address);
        var id = await factory.SubmitAsync();

        await factory.WaitForStatusAsync(id, ContactRequestEmailStatus.Sent);
        Assert.Equal(address, Assert.Single(factory.Mails.Sent).To);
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
        // The dispatcher logs right after saving the state, so the entry may follow a moment later.
        var until = DateTime.UtcNow.AddSeconds(5);
        while (!factory.Logs.Entries.Any(e => e.Level == LogLevel.Error && e.Message.Contains($"contact request {id} failed"))
               && DateTime.UtcNow < until)
        {
            await Task.Delay(20);
        }

        Assert.Contains(factory.Logs.Entries, e => e.Level == LogLevel.Error && e.Message.Contains($"contact request {id} failed"));
    }

    [Fact]
    public async Task MailsWaitingForTheContactAddress_GoOutAsSoonAsItIsSet_OtherFailuresStay()
    {
        var admin = await AdminAsync();
        var first = await factory.SubmitAsync("a@example.test");
        var second = await factory.SubmitAsync("b@example.test");
        var other = await factory.SubmitAsync("c@example.test");
        await factory.WaitForStatusAsync(first, ContactRequestEmailStatus.Failed); // no contact address yet
        await factory.WaitForStatusAsync(second, ContactRequestEmailStatus.Failed);
        await factory.WaitForStatusAsync(other, ContactRequestEmailStatus.Failed);

        // "other" failed for a different reason (the mail server), so setting the address must not touch it.
        var now = factory.Time.GetUtcNow().UtcDateTime;
        await factory.Emails.RequeueAsync(other, now.AddYears(1));
        await factory.Emails.MarkFailedAsync(other, 6, now, "TimeoutException: Mailserver nicht erreichbar");

        var failed = await JsonAsync(await admin.GetAsync("/api/admin/contact-request-emails?status=Failed"));
        var put = await admin.PutAsJsonAsync("/api/admin/settings", new { contactEmail = ContactEmail });

        Assert.Equal([first, second, other], failed.EnumerateArray().Select(e => e.GetProperty("contactRequestId").GetInt32()));
        Assert.Equal(ContactRequestEmailService.NoContactEmailError, failed[0].GetProperty("lastError").GetString());
        Assert.DoesNotContain("example.test", failed.GetRawText()); // no personal data in the list
        Assert.Equal(HttpStatusCode.OK, put.StatusCode);
        Assert.Equal(2, (await JsonAsync(put)).GetProperty("requeuedEmails").GetInt32());
        await factory.WaitForStatusAsync(first, ContactRequestEmailStatus.Sent);
        await factory.WaitForStatusAsync(second, ContactRequestEmailStatus.Sent);
        Assert.Equal(2, factory.Mails.Sent.Count);
        Assert.All(factory.Mails.Sent, m => Assert.Equal(ContactEmail, m.To));
        Assert.Equal(ContactRequestEmailStatus.Failed, (await factory.Emails.GetAsync(other))!.Status);
        Assert.Contains(factory.Logs.Entries, e => e.Message.Contains("2 mail(s) waiting for it were queued again"));
    }

    [Fact]
    public async Task RetryFailed_SendsTheFailedMailsAgain_ToTheCurrentAddress()
    {
        var admin = await AdminAsync();
        await SetContactEmailAsync(admin, "alt@schuelerfirma.example");
        factory.Mails.Failure = new TimeoutException("Mailserver nicht erreichbar");
        var first = await factory.SubmitAsync("a@example.test");
        var second = await factory.SubmitAsync("b@example.test");
        await factory.WaitForStatusAsync(first, ContactRequestEmailStatus.Failed);
        await factory.WaitForStatusAsync(second, ContactRequestEmailStatus.Failed);

        factory.Mails.Failure = null;
        var put = await admin.PutAsJsonAsync("/api/admin/settings", new { contactEmail = ContactEmail });
        var retry = await admin.PostAsync("/api/admin/contact-request-emails/retry-failed", null);

        Assert.Equal(0, (await JsonAsync(put)).GetProperty("requeuedEmails").GetInt32()); // not waiting for an address
        Assert.Equal(HttpStatusCode.OK, retry.StatusCode);
        Assert.Equal(2, (await JsonAsync(retry)).GetProperty("requeued").GetInt32());
        await factory.WaitForStatusAsync(first, ContactRequestEmailStatus.Sent);
        await factory.WaitForStatusAsync(second, ContactRequestEmailStatus.Sent);
        Assert.Equal(2, factory.Mails.Sent.Count);
        Assert.All(factory.Mails.Sent, m => Assert.Equal(ContactEmail, m.To));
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
    public async Task SendingAgain_AnswersA404ForUnknownRequests_AndA409WhileTheMailIsBeingSent()
    {
        var admin = await AdminAsync();
        await SetContactEmailAsync(admin, ContactEmail);
        var release = new TaskCompletionSource();
        factory.Mails.Gate = release.Task;
        var id = await factory.SubmitAsync();
        await factory.Mails.SendStarted.WaitAsync(TimeSpan.FromSeconds(10)); // the delivery is sending it right now

        var unknown = await admin.PostAsync("/api/admin/contact-requests/9999/email", null);
        var sending = await admin.PostAsync($"/api/admin/contact-requests/{id}/email", null);
        release.SetResult();

        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, sending.StatusCode);
        Assert.Equal("Die Mail zu dieser Anfrage wird gerade verschickt.", (await JsonAsync(sending)).GetProperty("detail").GetString());
        await factory.WaitForStatusAsync(id, ContactRequestEmailStatus.Sent);
        Assert.Single(factory.Mails.Sent);
    }

    /// <summary>Puts a sent mail back into the state "waiting for the next attempt after a failure", due in a day.</summary>
    private async Task<int> SubmitWaitingMailAsync(HttpClient admin)
    {
        await SetContactEmailAsync(admin, ContactEmail);
        var id = await factory.SubmitAsync();
        await factory.WaitForStatusAsync(id, ContactRequestEmailStatus.Sent);
        // Pending but due only tomorrow (fake time), so the background delivery leaves it alone; then as after a failure.
        await factory.Emails.RequeueAsync(id, factory.Time.GetUtcNow().UtcDateTime.AddDays(1));
        Assert.True(await factory.Emails.RescheduleAsync(
            id, 2, factory.Time.GetUtcNow().UtcDateTime.AddDays(1), "TimeoutException: Mailserver nicht erreichbar"));
        return id;
    }

    [Fact]
    public async Task SendingAgain_SendsAMailThatWaitsForItsNextAttempt_RightAway()
    {
        var admin = await AdminAsync();
        var id = await SubmitWaitingMailAsync(admin);

        var response = await admin.PostAsync($"/api/admin/contact-requests/{id}/email", null);

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        var state = await factory.WaitForStatusAsync(id, ContactRequestEmailStatus.Sent);
        Assert.Equal(2, factory.Mails.Sent.Count);
        Assert.Null(state.LastError);
    }

    [Fact]
    public async Task RetryFailed_AlsoSendsMailsThatWaitForTheirNextAttempt_RightAway()
    {
        var admin = await AdminAsync();
        var id = await SubmitWaitingMailAsync(admin);

        var retry = await admin.PostAsync("/api/admin/contact-request-emails/retry-failed", null);

        Assert.Equal(1, (await JsonAsync(retry)).GetProperty("requeued").GetInt32());
        await factory.WaitForStatusAsync(id, ContactRequestEmailStatus.Sent);
        Assert.Equal(2, factory.Mails.Sent.Count);
    }

    [Theory]
    [InlineData("Unbekannt")]
    [InlineData("2")]
    [InlineData("sent")]
    [InlineData("Sent,Failed")]
    public async Task TheList_AcceptsOnlyTheExactStatusNames(string status)
    {
        var response = await (await AdminAsync()).GetAsync($"/api/admin/contact-request-emails?status={Uri.EscapeDataString(status)}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await JsonAsync(response)).GetProperty("errors");
        Assert.Equal("Erlaubt sind Pending, Sent und Failed.", errors.GetProperty("status")[0].GetString());
    }

    [Fact]
    public async Task TheList_FiltersByStatus()
    {
        var admin = await AdminAsync();
        await SetContactEmailAsync(admin, ContactEmail);
        var id = await factory.SubmitAsync();
        await factory.WaitForStatusAsync(id, ContactRequestEmailStatus.Sent);

        var sent = await JsonAsync(await admin.GetAsync("/api/admin/contact-request-emails?status=Sent"));
        var failed = await JsonAsync(await admin.GetAsync("/api/admin/contact-request-emails?status=Failed"));

        Assert.Equal(id, Assert.Single(sent.EnumerateArray()).GetProperty("contactRequestId").GetInt32());
        Assert.Empty(failed.EnumerateArray());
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

    [Fact]
    public async Task Erase_FindsARequestWhoseAddressWasEnteredWithSpaces()
    {
        var admin = await AdminAsync();
        var id = await factory.SubmitAsync(" max@example.test ");

        var response = await admin.PostAsJsonAsync("/api/admin/personal-data/erase", new { email = "max@example.test" });

        Assert.Equal(1, (await JsonAsync(response)).GetProperty("deletedContactRequests").GetInt32());
        Assert.Null(await factory.Services.GetRequiredService<IContactRequestRepository>().GetByIdAsync(id));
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
