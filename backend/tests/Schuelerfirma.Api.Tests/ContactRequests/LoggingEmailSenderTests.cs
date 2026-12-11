using Microsoft.Extensions.Logging;
using Schuelerfirma.Api.Application.Email;
using Schuelerfirma.Api.Infrastructure.Email;
using Schuelerfirma.Api.Tests.Auth;

namespace Schuelerfirma.Api.Tests.ContactRequests;

public class LoggingEmailSenderTests
{
    [Fact]
    public async Task OnlyTheRecipientAndTheLength_AreLogged_EvenAtTheMostDetailedLevel()
    {
        var logs = new ListLoggerProvider();
        using var factory = LoggerFactory.Create(logging => logging.AddProvider(logs).SetMinimumLevel(LogLevel.Trace));
        var sender = new LoggingEmailSender(factory.CreateLogger<LoggingEmailSender>());

        await sender.SendAsync(new EmailMessage(
            "info@schuelerfirma.example", "erika@example.test", "Kontaktanfrage: Frage zum Kiosk", "Habt ihr morgen geöffnet?"));

        var entry = Assert.Single(logs.Entries);
        Assert.Contains("info@schuelerfirma.example", entry.Message);
        Assert.Contains("25 characters", entry.Message);
        Assert.DoesNotContain("erika@example.test", logs.AllText);
        Assert.DoesNotContain("Kiosk", logs.AllText);
        Assert.DoesNotContain("geöffnet", logs.AllText);
    }
}
