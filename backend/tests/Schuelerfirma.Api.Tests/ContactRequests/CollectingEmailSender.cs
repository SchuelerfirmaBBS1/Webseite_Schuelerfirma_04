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

    private readonly TaskCompletionSource sendStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>While set, every send waits for this task before it completes, e.g. to look at a mail being sent.</summary>
    public Task? Gate { get; set; }

    /// <summary>Completes when a send started waiting for <see cref="Gate"/>.</summary>
    public Task SendStarted => sendStarted.Task;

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

    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        if (Gate is { } gate)
        {
            sendStarted.TrySetResult();
            await gate.WaitAsync(cancellationToken);
        }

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
    }
}
