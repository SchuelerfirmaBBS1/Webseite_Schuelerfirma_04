namespace Schuelerfirma.Api.Application.ContactRequests;

/// <summary>An invalid input of the contact form.</summary>
/// <param name="Field">Name of the field (as in <see cref="ContactRequestInput"/>).</param>
/// <param name="Message">What is wrong, in German, for the visitor.</param>
public sealed record ContactRequestFieldError(string Field, string Message);

/// <summary>Result of <see cref="ContactRequestService.SubmitAsync"/>.</summary>
/// <param name="Errors">Every invalid field; empty when the form was accepted.</param>
/// <param name="ContactRequestId">
/// Id of the stored request (for logs and tests; never shown to the visitor), or <c>null</c> when nothing was stored:
/// the input was invalid or the honeypot field was filled.
/// </param>
public sealed record ContactRequestSubmitResult(IReadOnlyList<ContactRequestFieldError> Errors, int? ContactRequestId)
{
    /// <summary>Whether the visitor gets the success answer (also when a bot filled the honeypot field).</summary>
    public bool Accepted => Errors.Count == 0;
}
