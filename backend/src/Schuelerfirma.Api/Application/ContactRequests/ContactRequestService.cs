using Schuelerfirma.Api.Application.Abstractions;
using Schuelerfirma.Api.Application.Email;
using Schuelerfirma.Api.Domain;

namespace Schuelerfirma.Api.Application.ContactRequests;

/// <summary>
/// Contact requests (#15): receives the contact form of visitors and lets the team read, process and delete the
/// requests. Requests contain personal data, so logs name only ids, never names, addresses or text.
/// </summary>
public sealed class ContactRequestService(
    IContactRequestRepository requests,
    IEmailAddressValidator emailAddresses,
    EmailDeliverySignal deliverySignal,
    TimeProvider timeProvider,
    ILogger<ContactRequestService> logger)
{
    /// <summary>Page size of the admin list when none is given.</summary>
    public const int DefaultPageSize = 20;

    /// <summary>Largest page size of the admin list.</summary>
    public const int MaxPageSize = 100;

    /// <summary>Highest page number of the admin list; keeps the number of skipped requests far below <c>int.MaxValue</c>.</summary>
    public const int MaxPage = 100_000;

    /// <summary>
    /// Checks the form and stores the request together with its pending notification mail, then wakes the mail
    /// delivery. Does not wait for the mail server: sending happens in the background, and a failure there never
    /// reaches the visitor. When the honeypot field is filled, nothing is checked or stored, but the result looks like
    /// success, so a bot notices no difference.
    /// </summary>
    /// <remarks>
    /// Leading and trailing white space (including line breaks) is removed before the checks and not stored. Names,
    /// address and subject end up in mail headers, so line breaks and other control characters inside them are rejected.
    /// </remarks>
    public async Task<ContactRequestSubmitResult> SubmitAsync(ContactRequestInput input, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);

        if (!string.IsNullOrWhiteSpace(input.Website))
        {
            logger.LogInformation("Discarded a contact request with filled honeypot field");
            return new ContactRequestSubmitResult([], null);
        }

        var errors = Validate(input);
        if (errors.Count > 0)
        {
            return new ContactRequestSubmitResult(errors, null);
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var request = new ContactRequest
        {
            FirstName = input.FirstName!.Trim(),
            LastName = input.LastName!.Trim(),
            // Trimmed, so erasing by address (PersonalDataService) finds it: the column's collation does not ignore spaces.
            Email = input.Email!.Trim(),
            Subject = input.Subject!.Trim(),
            Message = input.Message!.Trim(),
            CreatedAt = now,
            Status = ContactRequestStatus.New,
        };

        await requests.AddAsync(request, now, cancellationToken);
        deliverySignal.Notify();

        logger.LogInformation("Received contact request {ContactRequestId}", request.ContactRequestId);
        return new ContactRequestSubmitResult([], request.ContactRequestId);
    }

    /// <summary>Returns one page of requests for the admin area, newest first.</summary>
    /// <param name="actingUserId">The logged-in user (for the log).</param>
    /// <param name="status">Only requests with this status, or all.</param>
    /// <param name="page">Page number, 1 to <see cref="MaxPage"/>.</param>
    /// <param name="pageSize">Requests per page, 1 to <see cref="MaxPageSize"/>.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    public async Task<ContactRequestPage> ListAsync(
        int actingUserId, ContactRequestStatus? status, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(page, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(page, MaxPage);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(pageSize, MaxPageSize);

        var result = await requests.ListAsync(status, (page - 1) * pageSize, pageSize, cancellationToken);

        logger.LogInformation(
            "User {ActorId} listed contact requests (status {Status}, page {Page})", actingUserId, status, page);
        return result;
    }

    /// <summary>Returns one request with its message, or <c>null</c>.</summary>
    public async Task<ContactRequest?> GetAsync(int actingUserId, int contactRequestId, CancellationToken cancellationToken = default)
    {
        var request = await requests.GetByIdAsync(contactRequestId, cancellationToken);
        if (request is not null)
        {
            logger.LogInformation("User {ActorId} opened contact request {ContactRequestId}", actingUserId, contactRequestId);
        }

        return request;
    }

    /// <summary>Sets the processing status of a request.</summary>
    /// <returns><c>false</c> when there is no such request.</returns>
    public async Task<bool> UpdateStatusAsync(
        int actingUserId, int contactRequestId, ContactRequestStatus status, CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(status))
        {
            throw new ArgumentOutOfRangeException(nameof(status), status, "Unknown status.");
        }

        var updated = await requests.UpdateStatusAsync(contactRequestId, status, cancellationToken);
        if (updated)
        {
            logger.LogInformation(
                "User {ActorId} set contact request {ContactRequestId} to {Status}", actingUserId, contactRequestId, status);
        }

        return updated;
    }

    /// <summary>
    /// Deletes a request with its notification mail (data protection: requests are not kept forever). A mail that was
    /// still waiting is not sent anymore.
    /// </summary>
    /// <returns><c>false</c> when there is no such request.</returns>
    public async Task<bool> DeleteAsync(int actingUserId, int contactRequestId, CancellationToken cancellationToken = default)
    {
        var deleted = await requests.DeleteAsync(contactRequestId, cancellationToken);
        if (deleted)
        {
            logger.LogInformation("User {ActorId} deleted contact request {ContactRequestId}", actingUserId, contactRequestId);
        }

        return deleted;
    }

    /// <summary>
    /// Reads a status name exactly as written (<c>New</c>, <c>InProgress</c>, <c>Done</c>). Unlike
    /// <see cref="Enum.TryParse{TEnum}(string, out TEnum)"/> it rejects numbers, so no undefined value gets stored.
    /// </summary>
    public static bool TryParseStatus(string? value, out ContactRequestStatus status)
    {
        foreach (var candidate in Enum.GetValues<ContactRequestStatus>())
        {
            if (string.Equals(candidate.ToString(), value, StringComparison.Ordinal))
            {
                status = candidate;
                return true;
            }
        }

        status = default;
        return false;
    }

    private List<ContactRequestFieldError> Validate(ContactRequestInput input)
    {
        var errors = new List<ContactRequestFieldError>();

        void Check(string field, string? value, string missing, int maxLength, string tooLong, bool singleLine, string invalid)
        {
            var trimmed = value?.Trim() ?? string.Empty;
            if (trimmed.Length == 0)
            {
                errors.Add(new ContactRequestFieldError(field, missing));
            }
            else if (trimmed.Any(c => char.IsControl(c) && (singleLine || c is not ('\n' or '\r' or '\t'))))
            {
                errors.Add(new ContactRequestFieldError(field, invalid));
            }
            else if (trimmed.Length > maxLength)
            {
                errors.Add(new ContactRequestFieldError(field, tooLong));
            }
        }

        Check(nameof(input.FirstName), input.FirstName, "Bitte einen Vornamen angeben.",
            ContactRequest.NameMaxLength, $"Der Vorname darf höchstens {ContactRequest.NameMaxLength} Zeichen lang sein.",
            singleLine: true, "Der Vorname darf keine Zeilenumbrüche oder Steuerzeichen enthalten.");
        Check(nameof(input.LastName), input.LastName, "Bitte einen Nachnamen angeben.",
            ContactRequest.NameMaxLength, $"Der Nachname darf höchstens {ContactRequest.NameMaxLength} Zeichen lang sein.",
            singleLine: true, "Der Nachname darf keine Zeilenumbrüche oder Steuerzeichen enthalten.");
        Check(nameof(input.Email), input.Email, "Bitte eine E-Mail-Adresse angeben.",
            ContactRequest.EmailMaxLength, $"Die E-Mail-Adresse darf höchstens {ContactRequest.EmailMaxLength} Zeichen lang sein.",
            singleLine: true, "Die E-Mail-Adresse ist ungültig.");
        Check(nameof(input.Subject), input.Subject, "Bitte einen Betreff angeben.",
            ContactRequest.SubjectMaxLength, $"Der Betreff darf höchstens {ContactRequest.SubjectMaxLength} Zeichen lang sein.",
            singleLine: true, "Der Betreff darf keine Zeilenumbrüche oder Steuerzeichen enthalten.");
        Check(nameof(input.Message), input.Message, "Bitte eine Nachricht eingeben.",
            ContactRequest.MessageMaxLength, $"Die Nachricht darf höchstens {ContactRequest.MessageMaxLength} Zeichen lang sein.",
            singleLine: false, "Die Nachricht enthält unzulässige Steuerzeichen.");

        // The address becomes the Reply-To of the notification mail, so it must be one the mail delivery can read.
        if (errors.All(e => e.Field != nameof(input.Email)) && !emailAddresses.IsDeliverable(input.Email!.Trim()))
        {
            errors.Add(new ContactRequestFieldError(nameof(input.Email), "Die E-Mail-Adresse ist ungültig."));
        }

        return errors;
    }
}
