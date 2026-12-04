using System.Threading.Channels;

namespace Schuelerfirma.Api.Application.Email;

/// <summary>
/// Wakes the mail delivery as soon as a mail is queued, so it does not wait for its next regular check. Losing a
/// signal is harmless: the delivery also checks the outbox regularly.
/// </summary>
public sealed class EmailDeliverySignal
{
    // Capacity 1: any number of signals before the next wait wakes the delivery once.
    private readonly Channel<bool> channel = Channel.CreateBounded<bool>(
        new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropWrite });

    /// <summary>Tells the delivery that there is something to send.</summary>
    public void Notify() => channel.Writer.TryWrite(true);

    /// <summary>Waits until <see cref="Notify"/> was called or <paramref name="timeout"/> has passed.</summary>
    /// <returns><c>true</c> if woken by a signal, <c>false</c> after the timeout.</returns>
    public async Task<bool> WaitAsync(TimeSpan timeout, TimeProvider timeProvider, CancellationToken cancellationToken)
    {
        using var timeoutSource = new CancellationTokenSource(timeout, timeProvider);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(timeoutSource.Token, cancellationToken);
        try
        {
            return await channel.Reader.ReadAsync(linked.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return false;
        }
    }
}
