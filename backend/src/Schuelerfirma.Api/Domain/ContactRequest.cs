namespace Schuelerfirma.Api.Domain;

/// <summary>Processing state of a <see cref="ContactRequest"/> in the admin area.</summary>
public enum ContactRequestStatus
{
    /// <summary>Not yet looked at.</summary>
    New,

    /// <summary>Someone is working on it.</summary>
    InProgress,

    /// <summary>Answered or otherwise finished.</summary>
    Done,
}

/// <summary>
/// A message a visitor sent through the contact form. Contains personal data: it is the only place where the
/// visitor's name, address and message are stored, and deleting it removes everything about the request
/// (including its <see cref="ContactRequestEmail"/>). All timestamps are UTC.
/// </summary>
public class ContactRequest
{
    /// <summary>Maximum length of <see cref="FirstName"/> and <see cref="LastName"/>.</summary>
    public const int NameMaxLength = 100;

    /// <summary>Maximum length of <see cref="Email"/>.</summary>
    public const int EmailMaxLength = 254;

    /// <summary>Maximum length of <see cref="Subject"/>.</summary>
    public const int SubjectMaxLength = 200;

    /// <summary>Maximum length of <see cref="Message"/>.</summary>
    public const int MessageMaxLength = 5000;

    /// <summary>Primary key.</summary>
    public int ContactRequestId { get; set; }

    /// <summary>First name of the visitor; plain text, never HTML.</summary>
    public string FirstName { get; set; } = string.Empty;

    /// <summary>Last name of the visitor; plain text, never HTML.</summary>
    public string LastName { get; set; } = string.Empty;

    /// <summary>E-mail address of the visitor (compared case-insensitively); used as Reply-To, never as sender.</summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>Subject entered by the visitor; plain text, never HTML.</summary>
    public string Subject { get; set; } = string.Empty;

    /// <summary>The message; plain text, never HTML.</summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>When the request was received. Set by the server.</summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>Processing state. New requests start with <see cref="ContactRequestStatus.New"/>.</summary>
    public ContactRequestStatus Status { get; set; } = ContactRequestStatus.New;
}
