using Schuelerfirma.Api.Application.Abstractions;
using Schuelerfirma.Api.Domain;

namespace Schuelerfirma.Api.Contracts.ContactRequests;

/// <summary>
/// A contact request in the admin list, without the message. Name, address and subject come from strangers: the admin
/// panel shows them only as text, never as HTML.
/// </summary>
/// <param name="ContactRequestId">Id of the request.</param>
/// <param name="FirstName">First name of the visitor.</param>
/// <param name="LastName">Last name of the visitor.</param>
/// <param name="Email">E-mail address of the visitor.</param>
/// <param name="Subject">Subject.</param>
/// <param name="CreatedAt">When the request was received (UTC).</param>
/// <param name="Status"><c>New</c>, <c>InProgress</c> or <c>Done</c>.</param>
public sealed record ContactRequestSummaryResponse(
    int ContactRequestId,
    string FirstName,
    string LastName,
    string Email,
    string Subject,
    DateTime CreatedAt,
    string Status)
{
    /// <summary>Maps a stored request.</summary>
    public static ContactRequestSummaryResponse From(ContactRequest request) => new(
        request.ContactRequestId,
        request.FirstName,
        request.LastName,
        request.Email,
        request.Subject,
        request.CreatedAt,
        request.Status.ToString());
}

/// <summary>
/// A contact request with its message. All texts come from strangers: the admin panel shows them only as text, never
/// as HTML (no <c>v-html</c>).
/// </summary>
/// <param name="ContactRequestId">Id of the request.</param>
/// <param name="FirstName">First name of the visitor.</param>
/// <param name="LastName">Last name of the visitor.</param>
/// <param name="Email">E-mail address of the visitor.</param>
/// <param name="Subject">Subject.</param>
/// <param name="Message">The message; may contain line breaks.</param>
/// <param name="CreatedAt">When the request was received (UTC).</param>
/// <param name="Status"><c>New</c>, <c>InProgress</c> or <c>Done</c>.</param>
public sealed record ContactRequestResponse(
    int ContactRequestId,
    string FirstName,
    string LastName,
    string Email,
    string Subject,
    string Message,
    DateTime CreatedAt,
    string Status)
{
    /// <summary>Maps a stored request.</summary>
    public static ContactRequestResponse From(ContactRequest request) => new(
        request.ContactRequestId,
        request.FirstName,
        request.LastName,
        request.Email,
        request.Subject,
        request.Message,
        request.CreatedAt,
        request.Status.ToString());
}

/// <summary>Answer of <c>GET /api/admin/contact-requests</c>: one page, newest first.</summary>
/// <param name="Items">The requests on this page.</param>
/// <param name="Page">Number of this page, starting at 1.</param>
/// <param name="PageSize">Requests per page.</param>
/// <param name="TotalCount">Requests matching the filter on all pages.</param>
public sealed record ContactRequestPageResponse(
    IReadOnlyList<ContactRequestSummaryResponse> Items,
    int Page,
    int PageSize,
    int TotalCount)
{
    /// <summary>Maps a page from the repository.</summary>
    public static ContactRequestPageResponse From(ContactRequestPage page, int number, int pageSize) =>
        new([.. page.Items.Select(ContactRequestSummaryResponse.From)], number, pageSize, page.TotalCount);
}

/// <summary>Body of <c>PUT /api/admin/contact-requests/{id}/status</c>.</summary>
/// <param name="Status"><c>New</c>, <c>InProgress</c> or <c>Done</c> (exactly as written).</param>
public sealed record UpdateContactRequestStatusRequest(string? Status);
