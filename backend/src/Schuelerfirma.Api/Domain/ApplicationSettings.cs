namespace Schuelerfirma.Api.Domain;

/// <summary>
/// Settings that admins change at runtime in the admin panel. There is exactly one row
/// (<see cref="SingletonId"/>); until it is saved for the first time every value is unset.
/// </summary>
public class ApplicationSettings
{
    /// <summary>Key of the only row.</summary>
    public const int SingletonId = 1;

    /// <summary>Maximum length of <see cref="ContactEmail"/>.</summary>
    public const int ContactEmailMaxLength = 254;

    /// <summary>Primary key; always <see cref="SingletonId"/>.</summary>
    public int ApplicationSettingsId { get; set; } = SingletonId;

    /// <summary>
    /// Address of the student company that receives the contact requests, or <c>null</c> while none is set
    /// (then no mail is sent and the notifications wait as failed).
    /// </summary>
    public string? ContactEmail { get; set; }
}
