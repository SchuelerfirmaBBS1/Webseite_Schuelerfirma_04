using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Schuelerfirma.Api.Application.Abstractions;
using Schuelerfirma.Api.Application.Auth;
using Schuelerfirma.Api.Application.ContactRequests;
using Schuelerfirma.Api.Contracts.ContactRequests;
using Schuelerfirma.Api.Domain;
using Schuelerfirma.Api.Infrastructure.Auth;

namespace Schuelerfirma.Api.Controllers;

/// <summary>
/// Contact requests in the admin area (#15): list, read, set the processing status, delete; and send the notification
/// mail again (#16). The texts come from strangers: the admin panel shows them only as text, never as HTML.
/// </summary>
[Route("api/admin/contact-requests")]
public class AdminContactRequestsController(ContactRequestService contactRequests, ContactRequestEmailService emails)
    : AdminApiController
{
    // The fallback policy and [HasPermission] guarantee a logged-in user here.
    private int ActingUserId => User.GetUserId()!.Value;

    /// <summary>Returns one page of contact requests, newest first, without the messages.</summary>
    /// <param name="status">Only requests with this status: <c>New</c>, <c>InProgress</c> or <c>Done</c>.</param>
    /// <param name="page">Page number, starting at 1.</param>
    /// <param name="pageSize">Requests per page, 1 to 100.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="200">The page.</response>
    /// <response code="400">Unknown status, or page or page size out of range.</response>
    [HttpGet]
    [HasPermission(Permissions.ContactRequestsRead)]
    [ProducesResponseType<ContactRequestPageResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? status,
        [FromQuery, Range(1, ContactRequestService.MaxPage, ErrorMessage = "Die Seite muss zwischen {1} und {2} liegen.")]
        int page = 1,
        [FromQuery, Range(1, ContactRequestService.MaxPageSize, ErrorMessage = "Die Seitengröße muss zwischen {1} und {2} liegen.")]
        int pageSize = ContactRequestService.DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        ContactRequestStatus? filter = null;
        if (status is not null)
        {
            if (!ExactEnum.TryParse<ContactRequestStatus>(status, out var parsed))
            {
                ModelState.AddModelError(nameof(status), ExactEnum.AllowedMessage<ContactRequestStatus>());
                return ValidationProblem();
            }

            filter = parsed;
        }

        var result = await contactRequests.ListAsync(ActingUserId, filter, page, pageSize, cancellationToken);
        return Ok(ContactRequestPageResponse.From(result, page, pageSize));
    }

    /// <summary>Returns one contact request with its message.</summary>
    /// <response code="200">The request.</response>
    /// <response code="404">There is no such contact request.</response>
    [HttpGet("{id:int}")]
    [HasPermission(Permissions.ContactRequestsRead)]
    [ProducesResponseType<ContactRequestResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ContactRequestResponse>> Get(int id, CancellationToken cancellationToken) =>
        await contactRequests.GetAsync(ActingUserId, id, cancellationToken) is { } request
            ? ContactRequestResponse.From(request)
            : NotFound();

    /// <summary>Sets the processing status of a contact request.</summary>
    /// <response code="204">Saved.</response>
    /// <response code="400">Unknown status.</response>
    /// <response code="404">There is no such contact request.</response>
    [HttpPut("{id:int}/status")]
    [HasPermission(Permissions.ContactRequestsUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateStatus(
        int id, UpdateContactRequestStatusRequest request, CancellationToken cancellationToken)
    {
        if (!ExactEnum.TryParse<ContactRequestStatus>(request.Status, out var status))
        {
            ModelState.AddModelError(nameof(request.Status), ExactEnum.AllowedMessage<ContactRequestStatus>());
            return ValidationProblem();
        }

        return await contactRequests.UpdateStatusAsync(ActingUserId, id, status, cancellationToken) ? NoContent() : NotFound();
    }

    /// <summary>
    /// Deletes a contact request together with its mail state (data protection). A notification mail that was still
    /// waiting is not sent anymore.
    /// </summary>
    /// <response code="204">Deleted.</response>
    /// <response code="404">There is no such contact request.</response>
    [HttpDelete("{id:int}")]
    [HasPermission(Permissions.ContactRequestsDelete)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken) =>
        await contactRequests.DeleteAsync(ActingUserId, id, cancellationToken) ? NoContent() : NotFound();

    /// <summary>
    /// Sends the notification mail of a request (again), e.g. because it did not arrive or was deleted from the mailbox.
    /// A mail that waits for its next attempt after a failure goes out now. The mail goes to the contact address valid now;
    /// the answer does not wait for the mail server.
    /// </summary>
    /// <response code="202">The mail is queued.</response>
    /// <response code="404">There is no such contact request.</response>
    /// <response code="409">The mail of this request is due and being sent right now.</response>
    [HttpPost("{id:int}/email")]
    [HasPermission(Permissions.EmailsManage)]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> SendEmail(int id, CancellationToken cancellationToken) =>
        await emails.SendAgainAsync(ActingUserId, id, cancellationToken) switch
        {
            RequeueResult.Requeued => Accepted(),
            RequeueResult.NotFound => NotFound(),
            _ => Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Nicht möglich",
                detail: "Die Mail zu dieser Anfrage wird gerade verschickt."),
        };
}
