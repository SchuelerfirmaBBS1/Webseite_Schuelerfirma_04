using System.ComponentModel.DataAnnotations;

namespace Schuelerfirma.Api.Infrastructure.Email;

/// <summary>Timing of the mail delivery (section <c>Email:Outbox</c>).</summary>
public sealed class EmailOutboxOptions
{
    /// <summary>Configuration section.</summary>
    public const string SectionName = "Email:Outbox";

    /// <summary>
    /// How often the delivery looks for due mails even without a signal (retries, mails queued before a restart).
    /// </summary>
    [Range(typeof(TimeSpan), "00:00:01", "01:00:00")]
    public TimeSpan PollInterval { get; set; } = TimeSpan.FromMinutes(1);

    /// <summary>
    /// Wait before the first retry; every further retry waits four times as long (1, 4, 16, 64, 256 minutes with the
    /// defaults).
    /// </summary>
    [Range(typeof(TimeSpan), "00:00:01", "1.00:00:00")]
    public TimeSpan RetryDelay { get; set; } = TimeSpan.FromMinutes(1);

    /// <summary>Attempts per mail before it is marked as failed and waits for an admin.</summary>
    [Range(1, 20)]
    public int MaxAttempts { get; set; } = 6;

    /// <summary>Mails sent per round; further due mails follow right after.</summary>
    [Range(1, 500)]
    public int BatchSize { get; set; } = 20;
}
