using System.Net;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json.Serialization;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Configurations;
using DotNet.Testcontainers.Containers;
using MailKit.Security;
using Microsoft.Extensions.Options;
using Schuelerfirma.Api.Application.ContactRequests;
using Schuelerfirma.Api.Application.Email;
using Schuelerfirma.Api.Domain;
using Schuelerfirma.Api.Infrastructure.Email;
using Xunit;

namespace Schuelerfirma.Api.Tests.ContactRequests;

/// <summary>
/// Starts two Mailpit test mail servers (Testcontainers): an open one without encryption and login, like a local
/// development setup, and a secured one that requires STARTTLS and a fixed login, like the mail server in production.
/// The secured one uses a certificate created here; nothing else trusts it.
/// </summary>
public sealed class MailpitFixture : IAsyncLifetime
{
    /// <summary>Image of the test mail server; fully qualified for Podman.</summary>
    public const string Image = "docker.io/axllent/mailpit:v1.35.0";

    /// <summary>The only login the secured server accepts.</summary>
    public const string Username = "webseite";

    /// <summary>Password of <see cref="Username"/>.</summary>
    public const string Password = "Test-Passwort-1!";

    private const int SmtpPort = 1025;
    private const int ApiPort = 8025;

    /// <summary>Creates the fixture with a fresh self-signed certificate for localhost.</summary>
    public MailpitFixture()
    {
        using var key = RSA.Create(2048);
        var request = new CertificateRequest("CN=localhost", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var names = new SubjectAlternativeNameBuilder();
        names.AddDnsName("localhost");
        names.AddIpAddress(IPAddress.Loopback);
        names.AddIpAddress(IPAddress.IPv6Loopback);
        request.CertificateExtensions.Add(names.Build());
        using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
        CertificateThumbprint = certificate.Thumbprint;

        Open = Mailpit().Build();
        Secured = Mailpit()
            .WithResourceMapping(Encoding.ASCII.GetBytes(certificate.ExportCertificatePem()), "/certs/cert.pem")
            .WithResourceMapping(Encoding.ASCII.GetBytes(key.ExportPkcs8PrivateKeyPem()), "/certs/key.pem")
            .WithEnvironment("MP_SMTP_TLS_CERT", "/certs/cert.pem")
            .WithEnvironment("MP_SMTP_TLS_KEY", "/certs/key.pem")
            .WithEnvironment("MP_SMTP_REQUIRE_STARTTLS", "true")
            .WithEnvironment("MP_SMTP_AUTH", $"{Username}:{Password}")
            .Build();
    }

    /// <summary>Accepts mails without encryption and without login.</summary>
    public IContainer Open { get; }

    /// <summary>Requires STARTTLS with the certificate of this fixture and the login <see cref="Username"/>.</summary>
    public IContainer Secured { get; }

    /// <summary>Thumbprint of the certificate of <see cref="Secured"/>.</summary>
    public string CertificateThumbprint { get; }

    /// <inheritdoc />
    public Task InitializeAsync() => Task.WhenAll(Open.StartAsync(), Secured.StartAsync());

    /// <inheritdoc />
    public async Task DisposeAsync()
    {
        await Open.DisposeAsync();
        await Secured.DisposeAsync();
    }

    /// <summary>SMTP settings for <paramref name="server"/>; the caller adds encryption and login.</summary>
    public static SmtpOptions SmtpFor(IContainer server) => new()
    {
        Host = server.Hostname,
        Port = server.GetMappedPublicPort(SmtpPort),
        Security = SmtpSecurity.None,
        From = "webseite@schuelerfirma.test",
        FromName = "Webseite Schülerfirma",
        Timeout = TimeSpan.FromSeconds(15),
    };

    /// <summary>Client for the REST API of <paramref name="server"/> (mails received so far).</summary>
    public static HttpClient ApiFor(IContainer server) =>
        new() { BaseAddress = new Uri($"http://{server.Hostname}:{server.GetMappedPublicPort(ApiPort)}/") };

    // Readiness is checked from the host (HTTP and SMTP port), not with "docker exec": rootless Podman resets exec
    // streams under load (see MySqlContainerFixture).
    private static ContainerBuilder Mailpit() => new ContainerBuilder()
        .WithImage(Image)
        .WithPortBinding(SmtpPort, true)
        .WithPortBinding(ApiPort, true)
        .WithWaitStrategy(Wait.ForUnixContainer().AddCustomWaitStrategy(new UntilMailpitAnswers()));

    private sealed class UntilMailpitAnswers : IWaitUntil
    {
        public async Task<bool> UntilAsync(IContainer container)
        {
            try
            {
                using var api = ApiFor(container);
                using var response = await api.GetAsync("api/v1/messages");
                if (!response.IsSuccessStatusCode)
                {
                    return false;
                }

                using var smtp = new TcpClient();
                await smtp.ConnectAsync(container.Hostname, container.GetMappedPublicPort(SmtpPort));
                return true;
            }
            catch (Exception exception) when (exception is HttpRequestException or SocketException or IOException)
            {
                return false;
            }
        }
    }
}

/// <summary>
/// <see cref="SmtpEmailSender"/> against a real (test) mail server: what arrives, encryption, login and the
/// certificate check. Everything else around the delivery (outbox, retries) is tested with a fake sender.
/// </summary>
public sealed class SmtpEmailSenderTests(MailpitFixture mailpit) : IClassFixture<MailpitFixture>
{
    private const string ContactEmail = "info@schuelerfirma.test";

    [Fact]
    public async Task WithoutEncryption_TheNotificationArrives_WithTheFixedSender_TheVisitorAsReplyTo_AndPlainText()
    {
        var request = NewRequest();
        await Sender(MailpitFixture.SmtpFor(mailpit.Open))
            .SendAsync(ContactRequestEmailComposer.Compose(request, ContactEmail));

        using var api = MailpitFixture.ApiFor(mailpit.Open);
        var summary = await WaitForMailAsync(api, request.Subject);
        Assert.Equal("webseite@schuelerfirma.test", summary.From.Address);
        Assert.Equal("Webseite Schülerfirma", summary.From.Name);
        Assert.Equal(ContactEmail, Assert.Single(summary.To).Address);
        Assert.Equal("erika@example.test", Assert.Single(summary.ReplyTo).Address);
        Assert.Equal($"Kontaktanfrage: {request.Subject}", summary.Subject);

        var mail = await api.GetFromJsonAsync<MailpitMessage>($"api/v1/message/{summary.Id}");
        Assert.Contains("Grüße aus Lüneburg", mail!.Text);
        Assert.Equal(string.Empty, mail.Html);

        var headers = await api.GetFromJsonAsync<Dictionary<string, string[]>>($"api/v1/message/{summary.Id}/headers");
        var contentType = Assert.Single(headers!["Content-Type"]);
        Assert.Contains("text/plain", contentType, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("utf-8", contentType, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task WithStartTlsAndLogin_TheMailArrives_SentByTheLoggedInUser()
    {
        var request = NewRequest();
        await Sender(Secured(), trustTestCertificate: true)
            .SendAsync(ContactRequestEmailComposer.Compose(request, ContactEmail));

        using var api = MailpitFixture.ApiFor(mailpit.Secured);
        var summary = await WaitForMailAsync(api, request.Subject);
        Assert.Equal(MailpitFixture.Username, summary.Username);
    }

    [Fact]
    public async Task AnUntrustedCertificate_IsRejected_AndNothingIsSent()
    {
        var request = NewRequest();

        await Assert.ThrowsAsync<SslHandshakeException>(() =>
            Sender(Secured()).SendAsync(ContactRequestEmailComposer.Compose(request, ContactEmail)));

        using var api = MailpitFixture.ApiFor(mailpit.Secured);
        Assert.Empty(await FindAsync(api, request.Subject));
    }

    [Fact]
    public async Task AWrongPassword_IsRejected_AndNothingIsSent()
    {
        var request = NewRequest();
        var settings = Secured();
        settings.Password = "Falsches-Passwort-1!";

        await Assert.ThrowsAsync<AuthenticationException>(() =>
            Sender(settings, trustTestCertificate: true).SendAsync(ContactRequestEmailComposer.Compose(request, ContactEmail)));

        using var api = MailpitFixture.ApiFor(mailpit.Secured);
        Assert.Empty(await FindAsync(api, request.Subject));
    }

    [Fact]
    public async Task WithoutEncryption_AServerThatRequiresStartTls_RefusesTheMail()
    {
        var request = NewRequest();
        var settings = Secured();
        settings.Security = SmtpSecurity.None;

        await Assert.ThrowsAnyAsync<Exception>(() =>
            Sender(settings).SendAsync(ContactRequestEmailComposer.Compose(request, ContactEmail)));

        using var api = MailpitFixture.ApiFor(mailpit.Secured);
        Assert.Empty(await FindAsync(api, request.Subject));
    }

    private SmtpOptions Secured()
    {
        var settings = MailpitFixture.SmtpFor(mailpit.Secured);
        settings.Security = SmtpSecurity.StartTls;
        settings.Username = MailpitFixture.Username;
        settings.Password = MailpitFixture.Password;
        return settings;
    }

    // Trusts exactly the certificate of the test server (pinned by thumbprint), nothing else.
    private SmtpEmailSender Sender(SmtpOptions settings, bool trustTestCertificate = false) =>
        new(Options.Create(settings))
        {
            ServerCertificateValidation = trustTestCertificate
                ? (_, certificate, _, _) => certificate is not null &&
                                            string.Equals(certificate.GetCertHashString(), mailpit.CertificateThumbprint,
                                                StringComparison.OrdinalIgnoreCase)
                : null,
        };

    // A unique subject per test: the tests share the servers.
    private static ContactRequest NewRequest() => new()
    {
        ContactRequestId = 42,
        FirstName = "Erika",
        LastName = "Mustermann",
        Email = "erika@example.test",
        Subject = $"Testanfrage {Guid.NewGuid():N}",
        Message = "Habt ihr morgen geöffnet?\nGrüße aus Lüneburg",
        CreatedAt = new DateTime(2026, 12, 11, 9, 30, 0, DateTimeKind.Utc),
        Status = ContactRequestStatus.New,
    };

    private static async Task<MailpitSummary> WaitForMailAsync(HttpClient api, string subject)
    {
        // Mailpit stores the mail right after accepting it; the wait only covers a slow test machine.
        for (var attempt = 0; attempt < 50; attempt++)
        {
            var found = await FindAsync(api, subject);
            if (found.Count > 0)
            {
                return Assert.Single(found);
            }

            await Task.Delay(100);
        }

        throw new Xunit.Sdk.XunitException($"No mail with the subject \"{subject}\" arrived.");
    }

    private static async Task<IReadOnlyList<MailpitSummary>> FindAsync(HttpClient api, string subject)
    {
        var list = await api.GetFromJsonAsync<MailpitMessages>("api/v1/messages?limit=500");
        return list!.Messages.Where(m => m.Subject.EndsWith(subject, StringComparison.Ordinal)).ToList();
    }

    private sealed record MailpitMessages([property: JsonPropertyName("messages")] List<MailpitSummary> Messages);

    private sealed record MailpitSummary(
        [property: JsonPropertyName("ID")] string Id,
        [property: JsonPropertyName("From")] MailpitAddress From,
        [property: JsonPropertyName("To")] List<MailpitAddress> To,
        [property: JsonPropertyName("ReplyTo")] List<MailpitAddress> ReplyTo,
        [property: JsonPropertyName("Subject")] string Subject,
        [property: JsonPropertyName("Username")] string? Username);

    private sealed record MailpitAddress(
        [property: JsonPropertyName("Name")] string Name,
        [property: JsonPropertyName("Address")] string Address);

    private sealed record MailpitMessage(
        [property: JsonPropertyName("Text")] string Text,
        [property: JsonPropertyName("HTML")] string Html);
}
