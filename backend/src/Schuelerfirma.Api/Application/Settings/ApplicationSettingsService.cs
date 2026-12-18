using Schuelerfirma.Api.Application.Abstractions;
using Schuelerfirma.Api.Application.ContactRequests;
using Schuelerfirma.Api.Application.Email;
using Schuelerfirma.Api.Domain;

namespace Schuelerfirma.Api.Application.Settings;

/// <summary>Result of <see cref="ApplicationSettingsService.UpdateContactEmailAsync"/>.</summary>
/// <param name="Settings">The saved settings.</param>
/// <param name="RequeuedEmails">Mails that had waited for a contact address and are sent now.</param>
public sealed record ContactEmailUpdate(ApplicationSettings Settings, int RequeuedEmails);

/// <summary>Reads and changes the settings of the admin panel; every change is logged with the acting user.</summary>
public sealed class ApplicationSettingsService(
    IApplicationSettingsRepository settings,
    IEmailAddressValidator addresses,
    ContactRequestEmailService emails,
    ILogger<ApplicationSettingsService> logger)
{
    /// <summary>Returns the current settings.</summary>
    public Task<ApplicationSettings> GetAsync(CancellationToken cancellationToken = default) =>
        settings.GetAsync(cancellationToken);

    /// <summary>
    /// Sets the address that receives the contact requests. Takes effect for every mail sent from now on, including
    /// mails that are queued again. Mails that failed only because no address was set are queued again right away.
    /// </summary>
    /// <returns>
    /// The saved settings, or <c>null</c> if <paramref name="contactEmail"/> is not a plain e-mail address the mail
    /// delivery can send to (<see cref="IEmailAddressValidator"/>).
    /// </returns>
    public async Task<ContactEmailUpdate?> UpdateContactEmailAsync(
        int actingUserId, string contactEmail, CancellationToken cancellationToken = default)
    {
        if (contactEmail.Length > ApplicationSettings.ContactEmailMaxLength || !addresses.IsDeliverable(contactEmail))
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

        var requeued = await emails.RequeueWaitingForContactEmailAsync(actingUserId, cancellationToken);
        return new ContactEmailUpdate(current, requeued);
    }
}
