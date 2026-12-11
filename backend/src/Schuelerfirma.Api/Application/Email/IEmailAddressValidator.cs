namespace Schuelerfirma.Api.Application.Email;

/// <summary>
/// Decides whether an address can be used as recipient of a mail. Addresses the application sends to (the contact
/// address in the settings) are checked with it when they are saved, so a saved address never makes every mail fail
/// later.
/// </summary>
public interface IEmailAddressValidator
{
    /// <summary>
    /// Whether <paramref name="address"/> is a plain address like <c>name@example.org</c> (no display name, comment or
    /// list) that the mail delivery reads exactly as written.
    /// </summary>
    bool IsDeliverable(string? address);
}
