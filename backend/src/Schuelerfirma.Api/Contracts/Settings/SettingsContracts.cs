using System.ComponentModel.DataAnnotations;
using Schuelerfirma.Api.Domain;

namespace Schuelerfirma.Api.Contracts.Settings;

/// <summary>Settings of the admin panel.</summary>
/// <param name="ContactEmail">Address that receives the contact requests, or <c>null</c> while none is set.</param>
public sealed record SettingsResponse(string? ContactEmail)
{
    /// <summary>Maps the stored settings.</summary>
    public static SettingsResponse From(ApplicationSettings settings) => new(settings.ContactEmail);
}

/// <summary>Answer of <c>PUT /api/admin/settings</c>.</summary>
/// <param name="ContactEmail">The saved contact address.</param>
/// <param name="RequeuedEmails">
/// Mails that had failed because no contact address was set and are sent now (for a hint in the admin panel).
/// </param>
public sealed record UpdateSettingsResponse(string? ContactEmail, int RequeuedEmails);

/// <summary>Body of <c>PUT /api/admin/settings</c>.</summary>
/// <param name="ContactEmail">A plain e-mail address like <c>info@example.org</c> (no display name).</param>
public sealed record UpdateSettingsRequest([Required, StringLength(320)] string ContactEmail);
