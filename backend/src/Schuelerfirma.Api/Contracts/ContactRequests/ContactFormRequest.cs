using Schuelerfirma.Api.Application.ContactRequests;

namespace Schuelerfirma.Api.Contracts.ContactRequests;

/// <summary>
/// Body of <c>POST /api/public/contact-requests</c>: what a visitor entered in the contact form. The server checks
/// every field and sets the time and status itself; other fields in the body (e.g. <c>createdAt</c>, <c>status</c>)
/// are ignored.
/// </summary>
/// <param name="FirstName">First name, at most 100 characters, one line.</param>
/// <param name="LastName">Last name, at most 100 characters, one line.</param>
/// <param name="Email">E-mail address for the answer, at most 254 characters.</param>
/// <param name="Subject">Subject, at most 200 characters, one line.</param>
/// <param name="Message">The message, at most 5000 characters; line breaks allowed.</param>
/// <param name="Website">
/// Honeypot against bots: the form contains this field hidden from people and always sends it empty.
/// </param>
public sealed record ContactFormRequest(
    string? FirstName,
    string? LastName,
    string? Email,
    string? Subject,
    string? Message,
    string? Website)
{
    /// <summary>Hands the input to the service, which validates it.</summary>
    public ContactRequestInput ToInput() => new(FirstName, LastName, Email, Subject, Message, Website);
}
