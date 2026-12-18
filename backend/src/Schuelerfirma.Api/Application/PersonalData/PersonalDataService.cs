using Schuelerfirma.Api.Application.Abstractions;

namespace Schuelerfirma.Api.Application.PersonalData;

/// <summary>Result of <see cref="PersonalDataService.EraseByEmailAsync"/>.</summary>
/// <param name="DeletedContactRequests">Deleted contact requests (their notification mails went with them).</param>
public sealed record PersonalDataErasure(int DeletedContactRequests);

/// <summary>
/// Right to erasure for visitors: removes everything the website stored about one e-mail address. New stores of
/// visitor data add their deletion here.
/// </summary>
public sealed class PersonalDataService(
    IContactRequestRepository contactRequests,
    ILogger<PersonalDataService> logger)
{
    /// <summary>
    /// Deletes all contact requests sent from <paramref name="email"/> (any spelling of upper/lower case), together
    /// with their notification mails. Mails already delivered to the mailbox of the student company are outside the
    /// website and must be deleted there.
    /// </summary>
    public async Task<PersonalDataErasure> EraseByEmailAsync(int actingUserId, string email, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);

        var deleted = await contactRequests.DeleteByEmailAsync(email.Trim(), cancellationToken);

        // Never the address itself: the log would keep what was just erased.
        logger.LogInformation(
            "User {ActorId} erased the personal data of one e-mail address: {ContactRequests} contact request(s)",
            actingUserId, deleted);
        return new PersonalDataErasure(deleted);
    }
}
