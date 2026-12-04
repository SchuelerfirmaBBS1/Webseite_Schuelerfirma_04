namespace Schuelerfirma.Api.Domain;

/// <summary>Delivery state of a <see cref="ContactRequestEmail"/>.</summary>
public enum ContactRequestEmailStatus
{
    /// <summary>Waiting to be sent (first attempt or a retry after <see cref="ContactRequestEmail.NextAttemptAt"/>).</summary>
    Pending,

    /// <summary>Handed over to the mail server.</summary>
    Sent,

    /// <summary>Gave up; stays until an admin sends it again.</summary>
    Failed,
}

/// <summary>
/// The notification mail of a <see cref="ContactRequest"/> (one to one, same key) – the outbox of the mail delivery.
/// Holds no personal data: the text is built from the request only when the mail is sent, and the recipient is the
/// contact address configured at that moment. Deleted together with its request. All timestamps are UTC.
/// </summary>
public class ContactRequestEmail
{
    /// <summary>Maximum length of <see cref="LastError"/>.</summary>
    public const int LastErrorMaxLength = 500;

    /// <summary>Primary key and at the same time the foreign key to the <see cref="ContactRequest"/>.</summary>
    public int ContactRequestId { get; set; }

    /// <summary>The request this mail belongs to. Loaded only by the methods that send the mail.</summary>
    public ContactRequest? ContactRequest { get; set; }

    /// <summary>Delivery state.</summary>
    public ContactRequestEmailStatus Status { get; set; } = ContactRequestEmailStatus.Pending;

    /// <summary>Failed delivery attempts since the mail was (re)queued.</summary>
    public int AttemptCount { get; set; }

    /// <summary>Earliest moment of the next attempt while <see cref="Status"/> is <see cref="ContactRequestEmailStatus.Pending"/>.</summary>
    public DateTime NextAttemptAt { get; set; }

    /// <summary>When the mail was handed over to the mail server, or <c>null</c>.</summary>
    public DateTime? SentAt { get; set; }

    /// <summary>When the delivery was given up, or <c>null</c>.</summary>
    public DateTime? FailedAt { get; set; }

    /// <summary>Short description of the last error (single line, no personal data), or <c>null</c>.</summary>
    public string? LastError { get; set; }
}
