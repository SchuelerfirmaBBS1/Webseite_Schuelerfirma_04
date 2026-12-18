using Schuelerfirma.Api.Domain;

namespace Schuelerfirma.Api.Application.Abstractions;

/// <summary>One page of <see cref="IContactRequestRepository.ListAsync"/>.</summary>
/// <param name="Items">The requests on this page, newest first.</param>
/// <param name="TotalCount">Number of requests matching the filter on all pages.</param>
public sealed record ContactRequestPage(IReadOnlyList<ContactRequest> Items, int TotalCount);

/// <summary>
/// Storage for contact requests. Returned requests are detached copies.
/// </summary>
/// <remarks>
/// EF Core: the e-mail address uses a case-insensitive collation and has an index (deleting by address). The
/// notification mail (<see cref="ContactRequestEmail"/>) references its request with cascading delete, so deleting
/// a request removes its mail state as well.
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
    /// Returns one page of requests (optionally only those with <paramref name="status"/>), newest first; requests
    /// received at the same time are ordered by descending id, so the pages never overlap.
    /// </summary>
    /// <param name="status">Only requests with this status, or all.</param>
    /// <param name="skip">Number of requests to skip (not negative).</param>
    /// <param name="take">Maximum number of requests on the page (positive).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task<ContactRequestPage> ListAsync(
        ContactRequestStatus? status, int skip, int take, CancellationToken cancellationToken = default);

    /// <summary>Sets the processing status of a request.</summary>
    /// <returns><c>false</c> when there is no such request.</returns>
    Task<bool> UpdateStatusAsync(int contactRequestId, ContactRequestStatus status, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes one request together with its notification mail; a mail that was still pending is not sent anymore.
    /// </summary>
    /// <returns><c>false</c> when there is no such request.</returns>
    Task<bool> DeleteAsync(int contactRequestId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes every request sent from <paramref name="email"/> (compared case-insensitively), together with their
    /// notification mails. For the visitor's right to erasure.
    /// </summary>
    /// <returns>The number of deleted requests.</returns>
    Task<int> DeleteByEmailAsync(string email, CancellationToken cancellationToken = default);
}
