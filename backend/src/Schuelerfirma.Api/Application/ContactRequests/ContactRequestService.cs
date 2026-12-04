using Schuelerfirma.Api.Application.Abstractions;
using Schuelerfirma.Api.Application.Email;
using Schuelerfirma.Api.Domain;

namespace Schuelerfirma.Api.Application.ContactRequests;

/// <summary>
/// Receives contact requests. The public endpoint of the contact form (#15) calls <see cref="SubmitAsync"/> after
/// validating the input – and not at all when the honeypot field is filled, so bots trigger no mail.
/// </summary>
public sealed class ContactRequestService(
    IContactRequestRepository requests,
    EmailDeliverySignal deliverySignal,
    TimeProvider timeProvider,
    ILogger<ContactRequestService> logger)
{
    /// <summary>
    /// Stores the request together with its pending notification mail and wakes the mail delivery. Does not wait for
    /// the mail server: sending happens in the background, and a failure there never reaches the visitor.
    /// </summary>
    /// <returns>The id of the new request (for logs; never shown to the visitor).</returns>
    /// <exception cref="ArgumentException">A single-line field contains a line break or another control character.</exception>
    public async Task<int> SubmitAsync(ContactRequestInput input, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);

        // Second line of defence for the mail headers; the endpoint already rejects these (#15).
        foreach (var (field, value) in new[]
                 {
                     (nameof(input.FirstName), input.FirstName), (nameof(input.LastName), input.LastName),
                     (nameof(input.Email), input.Email), (nameof(input.Subject), input.Subject),
                 })
        {
            if (value.Any(char.IsControl))
            {
                throw new ArgumentException("Single-line fields must not contain control characters.", field);
            }
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var request = new ContactRequest
        {
            FirstName = input.FirstName,
            LastName = input.LastName,
            // Trimmed, so erasing by address (PersonalDataService) finds it: the column's collation does not ignore spaces.
            Email = input.Email.Trim(),
            Subject = input.Subject,
            Message = input.Message,
            CreatedAt = now,
            Status = ContactRequestStatus.New,
        };

        await requests.AddAsync(request, now, cancellationToken);
        deliverySignal.Notify();

        // Only the id: the request contains personal data.
        logger.LogInformation("Received contact request {ContactRequestId}", request.ContactRequestId);
        return request.ContactRequestId;
    }
}
