using Schuelerfirma.Api.Application.Email;

namespace Schuelerfirma.Api.Tests.ContactRequests;

/// <summary>Fake mail server: collects the mails, or fails like an unreachable server while <see cref="Failure"/> is set.</summary>
public sealed class CollectingEmailSender : IEmailSender
{
    private readonly List<EmailMessage> sent = [];

    /// <summary>Thrown by every send while set.</summary>
    public Exception? Failure { get; set; }

    /// <summary>Called after a mail was "sent" successfully, e.g. to simulate a shutdown right after sending.</summary>
    public Action? AfterSend { get; set; }

    /// <summary>Number of send calls, failed ones included.</summary>
    public int Calls { get; private set; }

    /// <summary>The mails sent so far.</summary>
    public IReadOnlyList<EmailMessage> Sent
    {
        get
        {
            lock (sent)
            {
                return [.. sent];
            }
        }
    }

    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        lock (sent)
        {
            Calls++;
            if (Failure is not null)
            {
                throw Failure;
            }

            sent.Add(message);
        }

        AfterSend?.Invoke();
        return Task.CompletedTask;
    }
}
