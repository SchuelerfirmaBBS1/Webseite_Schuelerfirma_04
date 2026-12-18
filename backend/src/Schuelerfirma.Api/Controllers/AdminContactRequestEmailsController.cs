using Microsoft.AspNetCore.Mvc;
using Schuelerfirma.Api.Application.Auth;
using Schuelerfirma.Api.Application.ContactRequests;
using Schuelerfirma.Api.Contracts.ContactRequests;
using Schuelerfirma.Api.Domain;
using Schuelerfirma.Api.Infrastructure.Auth;

namespace Schuelerfirma.Api.Controllers;

/// <summary>
/// Delivery state of the contact request mails (#16): see which mails are pending, sent or failed, and send the failed
/// ones again once the cause (mail server, contact address) is fixed.
/// </summary>
[Route("api/admin/contact-request-emails")]
public class AdminContactRequestEmailsController(ContactRequestEmailService emails) : AdminApiController
{
    // The fallback policy and [HasPermission] guarantee a logged-in user here.
    private int ActingUserId => User.GetUserId()!.Value;

    /// <summary>Returns the delivery state of the contact request mails, ordered by request id.</summary>
    /// <param name="status">Only mails with this state: <c>Pending</c>, <c>Sent</c> or <c>Failed</c>.</param>
    /// <param name="cancellationToken">Aborts the request.</param>
    /// <response code="200">The mail states.</response>
    /// <response code="400">Unknown status (only the exact names are accepted, no numbers).</response>
    [HttpGet]
    [HasPermission(Permissions.EmailsManage)]
    [ProducesResponseType<IReadOnlyList<ContactRequestEmailResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetAll([FromQuery] string? status, CancellationToken cancellationToken)
    {
        ContactRequestEmailStatus? filter = null;
        if (status is not null)
        {
            if (!ExactEnum.TryParse<ContactRequestEmailStatus>(status, out var parsed))
            {
                ModelState.AddModelError(nameof(status), ExactEnum.AllowedMessage<ContactRequestEmailStatus>());
                return ValidationProblem();
            }

            filter = parsed;
        }

        IReadOnlyList<ContactRequestEmailResponse> result =
            [.. (await emails.ListAsync(filter, cancellationToken)).Select(ContactRequestEmailResponse.From)];
        return Ok(result);
    }

    /// <summary>
    /// Queues every failed mail again and sends the mails that wait for their next attempt after a failure right away
    /// (e.g. once the mail server is back). They go out to the contact address valid now.
    /// </summary>
    /// <response code="200">How many mails were queued again.</response>
    [HttpPost("retry-failed")]
    [HasPermission(Permissions.EmailsManage)]
    [ProducesResponseType<RetryFailedEmailsResponse>(StatusCodes.Status200OK)]
    public async Task<RetryFailedEmailsResponse> RetryFailed(CancellationToken cancellationToken) =>
        new(await emails.RetryFailedAsync(ActingUserId, cancellationToken));
}
