using Schuelerfirma.Api.Application.Abstractions;
using Schuelerfirma.Api.Application.Auth;
using Schuelerfirma.Api.Domain;

namespace Schuelerfirma.Api.Application.Settings;

/// <summary>Reads and changes the settings of the admin panel; every change is logged with the acting user.</summary>
public sealed class ApplicationSettingsService(
    IApplicationSettingsRepository settings,
    ILogger<ApplicationSettingsService> logger)
{
    /// <summary>Returns the current settings.</summary>
    public Task<ApplicationSettings> GetAsync(CancellationToken cancellationToken = default) =>
        settings.GetAsync(cancellationToken);

    /// <summary>
    /// Sets the address that receives the contact requests. Takes effect for every mail sent from now on, including
    /// mails that are queued again.
    /// </summary>
    /// <returns>The saved settings, or <c>null</c> if <paramref name="contactEmail"/> is not a plain e-mail address.</returns>
    public async Task<ApplicationSettings?> UpdateContactEmailAsync(
        int actingUserId, string contactEmail, CancellationToken cancellationToken = default)
    {
        if (!AccountRules.IsValidEmail(contactEmail) || contactEmail.Length > ApplicationSettings.ContactEmailMaxLength)
        {
            return null;
        }

        var current = await settings.GetAsync(cancellationToken);
        var previous = current.ContactEmail;
        current.ContactEmail = contactEmail;
        await settings.SaveAsync(current, cancellationToken);

        // The time comes with the log entry. Both addresses belong to the student company, not to visitors, and were
        // validated on saving (no control characters), so they are logged in full.
        logger.LogInformation(
            "User {ActorId} changed the contact e-mail address from {OldContactEmail} to {NewContactEmail}",
            actingUserId, previous ?? "(none)", contactEmail);
        return current;
    }
}
