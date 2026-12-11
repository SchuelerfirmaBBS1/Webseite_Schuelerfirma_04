using Schuelerfirma.Api.Domain;

namespace Schuelerfirma.Api.Application.Abstractions;

/// <summary>
/// Storage for contact requests. Returned requests are detached copies.
/// </summary>
/// <remarks>
/// EF Core: the e-mail address uses a case-insensitive collation and has an index (deleting by address). The
/// notification mail (<see cref="ContactRequestEmail"/>) references its request with cascading delete, so deleting
/// a request removes its mail state as well. Listing, status changes and deleting single requests follow with #15.
/// </remarks>
public interface IContactRequestRepository
{
    /// <summary>
    /// Saves a new request together with its notification mail (<see cref="ContactRequestEmailStatus.Pending"/>, due at
    /// <paramref name="now"/>) in one transaction and sets <see cref="ContactRequest.ContactRequestId"/> on
    /// <paramref name="request"/>.
    /// </summary>
    Task AddAsync(ContactRequest request, DateTime now, CancellationToken cancellationToken = default);

    /// <summary>Returns the request with the given id, or <c>null</c>.</summary>
    Task<ContactRequest?> GetByIdAsync(int contactRequestId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes every request sent from <paramref name="email"/> (compared case-insensitively), together with their
    /// notification mails. For the visitor's right to erasure.
    /// </summary>
    /// <returns>The number of deleted requests.</returns>
    Task<int> DeleteByEmailAsync(string email, CancellationToken cancellationToken = default);
}
