namespace Schuelerfirma.Api.Application.ContactRequests;

/// <summary>What a visitor entered in the contact form, already validated by the endpoint (#15).</summary>
/// <param name="FirstName">First name (single line).</param>
/// <param name="LastName">Last name (single line).</param>
/// <param name="Email">E-mail address of the visitor (single line).</param>
/// <param name="Subject">Subject (single line).</param>
/// <param name="Message">The message; may contain line breaks.</param>
public sealed record ContactRequestInput(string FirstName, string LastName, string Email, string Subject, string Message);
