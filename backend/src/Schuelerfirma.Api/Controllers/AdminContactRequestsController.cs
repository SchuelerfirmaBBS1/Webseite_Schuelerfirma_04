using Microsoft.AspNetCore.Mvc;
using Schuelerfirma.Api.Application.Abstractions;
using Schuelerfirma.Api.Application.Auth;
using Schuelerfirma.Api.Application.ContactRequests;
using Schuelerfirma.Api.Infrastructure.Auth;

namespace Schuelerfirma.Api.Controllers;

/// <summary>
/// Contact requests in the admin area. For now only sending the notification mail again (#16); listing, details,
/// status and deleting follow with #15.
/// </summary>
[Route("api/admin/contact-requests")]
public class AdminContactRequestsController(ContactRequestEmailService emails) : AdminApiController
{
    // The fallback policy and [HasPermission] guarantee a logged-in user here.
    private int ActingUserId => User.GetUserId()!.Value;

    /// <summary>
    /// Sends the notification mail of a request (again), e.g. because it did not arrive or was deleted from the mailbox.
    /// The mail goes to the contact address valid now; the answer does not wait for the mail server.
    /// </summary>
    /// <response code="202">The mail is queued.</response>
    /// <response code="404">There is no such contact request.</response>
    /// <response code="409">The mail of this request is already waiting to be sent.</response>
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
                detail: "Die Mail zu dieser Anfrage wartet bereits auf den Versand."),
        };
}
