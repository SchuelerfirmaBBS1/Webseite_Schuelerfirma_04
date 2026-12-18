using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Schuelerfirma.Api.Application.ContactRequests;
using Schuelerfirma.Api.Contracts.ContactRequests;
using Schuelerfirma.Api.Infrastructure.Http;

namespace Schuelerfirma.Api.Controllers;

/// <summary>
/// The contact form for visitors (#15). There is deliberately no endpoint to read requests here: only the team sees
/// them, in the admin area.
/// </summary>
[Route("api/public/contact-requests")]
public class PublicContactRequestsController(ContactRequestService contactRequests) : PublicApiController
{
    /// <summary>Largest accepted body; enough for the longest valid message even with every character escaped.</summary>
    public const long MaxBodyBytes = 64 * 1024;

    /// <summary>
    /// Sends a message to the team. Needs the CSRF token from <c>GET /api/auth/csrf</c>. The answer contains no id;
    /// the notification mail goes out in the background, and a problem there never reaches the visitor.
    /// </summary>
    /// <response code="202">Received.</response>
    /// <response code="400">A field is missing or invalid; the messages are at the fields.</response>
    /// <response code="413">The body is too large.</response>
    [HttpPost]
    [EnableRateLimiting(RateLimitPolicies.Contact)]
    [RequestSizeLimit(MaxBodyBytes)]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status413PayloadTooLarge)]
    public async Task<IActionResult> Submit(ContactFormRequest request, CancellationToken cancellationToken)
    {
        var result = await contactRequests.SubmitAsync(request.ToInput(), cancellationToken);
        if (result.Accepted)
        {
            return Accepted();
        }

        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(error.Field, error.Message);
        }

        return ValidationProblem();
    }
}
