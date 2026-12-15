using Microsoft.AspNetCore.Mvc;
using Schuelerfirma.Api.Application.Auth;
using Schuelerfirma.Api.Application.Events;
using Schuelerfirma.Api.Application.Images;
using Schuelerfirma.Api.Application.Products;
using Schuelerfirma.Api.Contracts.Events;
using Schuelerfirma.Api.Contracts.Images;
using Schuelerfirma.Api.Infrastructure.Auth;
using Schuelerfirma.Api.Infrastructure.Images;

namespace Schuelerfirma.Api.Controllers;

/// <summary>
/// Images of an event in the admin area (#14): upload, edit, delete. Every upload is checked and converted
/// (<see cref="IImageProcessor"/>) before it is stored. The files are delivered by the public endpoint, because every
/// event is public. Permissions are the general image permissions (<c>images.*</c>), not those of the products.
/// </summary>
[Route("api/admin/events/{eventId:int}/images")]
public class AdminEventImagesController(EventImageService eventImages) : AdminApiController
{
    // The fallback policy and [HasPermission] guarantee a logged-in user here.
    private int ActingUserId => User.GetUserId()!.Value;

    /// <summary>
    /// Uploads one or more images (form field <c>files</c>). Allowed are JPEG, PNG and WebP; they are turned upright,
    /// scaled down and stored without metadata. If one file is rejected, none is stored.
    /// </summary>
    /// <remarks>
    /// No <c>param</c> tags on purpose: with them, the generated OpenAPI document gives the form the description of
    /// the cancellation token.
    /// </remarks>
    /// <response code="201">The new images, appended after the existing ones.</response>
    /// <response code="400">No file, too many files, or a file is not a supported image (message at <c>files</c>).</response>
    /// <response code="404">There is no such event.</response>
    /// <response code="413">The request or a file is too large.</response>
    [HttpPost]
    [HasPermission(Permissions.ImagesUpload)]
    [ImageUploadLimits]
    [Consumes("multipart/form-data")]
    [ProducesResponseType<IReadOnlyList<ImageResponse>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status413PayloadTooLarge)]
    public async Task<IActionResult> Upload(int eventId, IFormFileCollection? files, CancellationToken cancellationToken)
    {
        var uploads = new List<ImageUpload>(files?.Count ?? 0);
        foreach (var file in files ?? Enumerable.Empty<IFormFile>())
        {
            using var stream = new MemoryStream((int)file.Length);
            await file.CopyToAsync(stream, cancellationToken);
            uploads.Add(new ImageUpload(file.FileName, stream.ToArray()));
        }

        var result = await eventImages.UploadAsync(ActingUserId, eventId, uploads, cancellationToken);
        if (result.Error != CatalogError.None)
        {
            return this.ToActionResult(result);
        }

        IReadOnlyList<ImageResponse> created = [.. result.Value!.Select(EventImageResponses.ForAdmin)];
        return Created($"/api/admin/events/{eventId}", created);
    }

    /// <summary>Changes description, position and main-image flag of an image.</summary>
    /// <response code="200">The changed image.</response>
    /// <response code="400">An input is invalid.</response>
    /// <response code="404">The event has no such image.</response>
    [HttpPut("{imageId:int}")]
    [HasPermission(Permissions.ImagesUpdate)]
    [ProducesResponseType<ImageResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(int eventId, int imageId, UpdateImageRequest request, CancellationToken cancellationToken)
    {
        var result = await eventImages.UpdateAsync(ActingUserId, eventId, imageId, request.ToInput(), cancellationToken);
        return result.Error == CatalogError.None ? Ok(EventImageResponses.ForAdmin(result.Value!)) : this.ToActionResult(result);
    }

    /// <summary>Deletes an image together with its data.</summary>
    /// <response code="204">Deleted.</response>
    /// <response code="404">The event has no such image.</response>
    [HttpDelete("{imageId:int}")]
    [HasPermission(Permissions.ImagesDelete)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int eventId, int imageId, CancellationToken cancellationToken)
    {
        var result = await eventImages.DeleteAsync(ActingUserId, eventId, imageId, cancellationToken);
        return result.Error == CatalogError.None ? NoContent() : this.ToActionResult(result);
    }
}
