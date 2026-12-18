namespace Schuelerfirma.Api.Application.ContactRequests;

/// <summary>
/// What a visitor entered in the contact form, unchecked; <see cref="ContactRequestService.SubmitAsync"/> validates it.
/// A missing field is <c>null</c>.
/// </summary>
/// <param name="FirstName">First name (single line).</param>
/// <param name="LastName">Last name (single line).</param>
/// <param name="Email">E-mail address of the visitor (single line).</param>
/// <param name="Subject">Subject (single line).</param>
/// <param name="Message">The message; may contain line breaks.</param>
/// <param name="Website">
/// Honeypot: a field people do not see in the form. Only bots fill it; then nothing is stored.
/// </param>
public sealed record ContactRequestInput(
    string? FirstName,
    string? LastName,
    string? Email,
    string? Subject,
    string? Message,
    string? Website = null);
