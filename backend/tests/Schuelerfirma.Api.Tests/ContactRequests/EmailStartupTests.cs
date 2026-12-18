using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Schuelerfirma.Api.Application.Email;
using Schuelerfirma.Api.Infrastructure.Email;
using Schuelerfirma.Api.Infrastructure.InMemory;
using Schuelerfirma.Api.Tests.Integration;

namespace Schuelerfirma.Api.Tests.ContactRequests;

public class EmailStartupTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static void Smtp(
        IWebHostBuilder builder, string? host, string? from = "webseite@example.test", string security = "StartTls") =>
        builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
            new Dictionary<string, string?> { ["Smtp:Host"] = host, ["Smtp:From"] = from, ["Smtp:Security"] = security }));

    [Fact]
    public void Development_WithoutMailServer_OnlyLogsTheMails()
    {
        Assert.IsType<LoggingEmailSender>(factory.Services.GetRequiredService<IEmailSender>());
    }

    [Fact]
    public void WithAMailServer_TheMailsGoThroughSmtp()
    {
        using var withSmtp = factory.WithWebHostBuilder(builder => Smtp(builder, "smtp.invalid"));

        Assert.IsType<SmtpEmailSender>(withSmtp.Services.GetRequiredService<IEmailSender>());
    }

    [Theory]
    [InlineData(null, "webseite@example.test", "Smtp:Host")]
    [InlineData("smtp.invalid", null, "Smtp:From")]
    [InlineData("smtp.invalid", "Webseite <webseite@example.test>", "Smtp:From")]
    public void Production_WithoutAValidMailServer_RefusesToStart(string? host, string? from, string expected)
    {
        using var production = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            Smtp(builder, host, from);
            builder.ConfigureServices(services => services.AddInMemoryPersistence());
        });

        var exception = Assert.ThrowsAny<Exception>(() => production.CreateHttpsClient());

        Assert.Contains(expected, exception.ToString());
    }

    [Theory]
    [InlineData("info.@example.test")]
    [InlineData("webseite@example.test.")]
    public void Production_WithASenderTheMailDeliveryCannotRead_RefusesToStart(string from)
    {
        using var production = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            Smtp(builder, "smtp.invalid", from);
            builder.ConfigureServices(services => services.AddInMemoryPersistence());
        });

        var exception = Assert.ThrowsAny<Exception>(() => production.CreateHttpsClient());

        Assert.Contains("Smtp:From", exception.ToString());
    }

    [Fact]
    public void Production_WithoutEncryption_RefusesToStart()
    {
        using var production = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            Smtp(builder, "smtp.invalid", security: "None");
            builder.ConfigureServices(services => services.AddInMemoryPersistence());
        });

        var exception = Assert.ThrowsAny<Exception>(() => production.CreateHttpsClient());

        Assert.Contains("Smtp:Security = None is only allowed in Development", exception.ToString());
    }

    [Fact]
    public void Development_AllowsAnUnencryptedLocalTestServer()
    {
        using var development = factory.WithWebHostBuilder(builder => Smtp(builder, "localhost", security: "None"));

        Assert.IsType<SmtpEmailSender>(development.Services.GetRequiredService<IEmailSender>());
    }

    [Fact]
    public void TheOutboxTiming_IsValidatedOnStart()
    {
        using var broken = factory.WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
                new Dictionary<string, string?> { ["Email:Outbox:MaxAttempts"] = "0" })));

        var exception = Assert.ThrowsAny<Exception>(() => broken.CreateHttpsClient());

        Assert.Contains("MaxAttempts", exception.ToString());
    }
}
