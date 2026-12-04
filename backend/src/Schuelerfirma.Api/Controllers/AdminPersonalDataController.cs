using Microsoft.AspNetCore.Mvc;
using Schuelerfirma.Api.Application.Auth;
using Schuelerfirma.Api.Application.PersonalData;
using Schuelerfirma.Api.Contracts.PersonalData;
using Schuelerfirma.Api.Infrastructure.Auth;

namespace Schuelerfirma.Api.Controllers;

/// <summary>Right to erasure for visitors of the website (#16).</summary>
[Route("api/admin/personal-data")]
public class AdminPersonalDataController(PersonalDataService personalData) : AdminApiController
{
    // The fallback policy and [HasPermission] guarantee a logged-in user here.
    private int ActingUserId => User.GetUserId()!.Value;

    /// <summary>
    /// Deletes everything stored about a visitor's e-mail address: all contact requests sent from it, including their
    /// mail state. A POST with the address in the body, so it never appears in URLs or access logs. Mails already in
    /// the mailbox of the student company must be deleted there.
    /// </summary>
    /// <response code="200">What was deleted (0 if nothing was stored).</response>
    /// <response code="400">No address given.</response>
    [HttpPost("erase")]
    [HasPermission(Permissions.PersonalDataErase)]
    [ProducesResponseType<ErasePersonalDataResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Erase(ErasePersonalDataRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Email))
        {
            ModelState.AddModelError(nameof(request.Email), "Bitte eine E-Mail-Adresse angeben.");
            return ValidationProblem();
        }

        var erased = await personalData.EraseByEmailAsync(ActingUserId, request.Email, cancellationToken);
        return Ok(new ErasePersonalDataResponse(erased.DeletedContactRequests));
    }
}
