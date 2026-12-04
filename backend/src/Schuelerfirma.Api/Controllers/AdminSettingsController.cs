using Microsoft.AspNetCore.Mvc;
using Schuelerfirma.Api.Application.Auth;
using Schuelerfirma.Api.Application.Settings;
using Schuelerfirma.Api.Contracts.Settings;
using Schuelerfirma.Api.Infrastructure.Auth;

namespace Schuelerfirma.Api.Controllers;

/// <summary>Settings of the admin panel, such as the address that receives the contact requests (#16).</summary>
[Route("api/admin/settings")]
public class AdminSettingsController(ApplicationSettingsService settings) : AdminApiController
{
    // The fallback policy and [HasPermission] guarantee a logged-in user here.
    private int ActingUserId => User.GetUserId()!.Value;

    /// <summary>Returns the settings. <c>contactEmail</c> is <c>null</c> until it is set for the first time.</summary>
    /// <response code="200">The settings.</response>
    [HttpGet]
    [HasPermission(Permissions.SettingsManage)]
    [ProducesResponseType<SettingsResponse>(StatusCodes.Status200OK)]
    public async Task<SettingsResponse> Get(CancellationToken cancellationToken) =>
        SettingsResponse.From(await settings.GetAsync(cancellationToken));

    /// <summary>
    /// Changes the address that receives the contact requests. Applies to every mail sent from now on, also to mails
    /// that are sent again.
    /// </summary>
    /// <response code="200">The changed settings.</response>
    /// <response code="400">The address is not a plain e-mail address.</response>
    [HttpPut]
    [HasPermission(Permissions.SettingsManage)]
    [ProducesResponseType<SettingsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Update(UpdateSettingsRequest request, CancellationToken cancellationToken)
    {
        var saved = await settings.UpdateContactEmailAsync(ActingUserId, request.ContactEmail, cancellationToken);
        if (saved is null)
        {
            ModelState.AddModelError(nameof(request.ContactEmail), "Die E-Mail-Adresse ist ungültig.");
            return ValidationProblem();
        }

        return Ok(SettingsResponse.From(saved));
    }
}
