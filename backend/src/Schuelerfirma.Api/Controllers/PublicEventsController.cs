using Microsoft.AspNetCore.Mvc;
using Schuelerfirma.Api.Application.Events;
using Schuelerfirma.Api.Contracts.Events;
using Schuelerfirma.Api.Contracts.Images;

namespace Schuelerfirma.Api.Controllers;

/// <summary>
/// Events for visitors of the website (#14). Every event is public; the lists are not paged and always contain all
/// upcoming or all past events.
/// </summary>
[Route("api/public/events")]
public class PublicEventsController(EventService events, EventImageService eventImages) : PublicApiController
{
    /// <summary>
    /// Returns all upcoming events (not ended yet, including running ones; soonest first) or all past events (most
    /// recent first). "Now" is the current time in Berlin.
    /// </summary>
    /// <param name="mode"><c>upcoming</c> (default) or <c>past</c>.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="200">The events.</response>
    /// <response code="400">An unknown <c>mode</c>.</response>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<PublicEventResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<PublicEventResponse>>> GetAll([FromQuery] string? mode, CancellationToken cancellationToken)
    {
        EventListMode listMode;
        if (string.IsNullOrEmpty(mode) || string.Equals(mode, "upcoming", StringComparison.OrdinalIgnoreCase))
        {
            listMode = EventListMode.Upcoming;
        }
        else if (string.Equals(mode, "past", StringComparison.OrdinalIgnoreCase))
        {
            listMode = EventListMode.Past;
        }
        else
        {
            ModelState.AddModelError(nameof(mode), "Erlaubt sind nur „upcoming“ und „past“.");
            return ValidationProblem();
        }

        return Ok((await events.GetEventsAsync(listMode, cancellationToken)).Select(PublicEventResponse.From).ToList());
    }

    /// <summary>Returns one event with all its images.</summary>
    /// <response code="200">The event.</response>
    /// <response code="404">There is no such event.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType<PublicEventResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PublicEventResponse>> Get(int id, CancellationToken cancellationToken) =>
        await events.GetEventAsync(id, cancellationToken) is { } found ? PublicEventResponse.From(found) : NotFound();

    /// <summary>Returns an image file of an event.</summary>
    /// <param name="eventId">The event.</param>
    /// <param name="imageId">The image of that event.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="200">The image; cacheable for one day (<see cref="ImageCaching.PublicCacheControl"/>).</response>
    /// <response code="404">Unknown, or an image of another event (same answer).</response>
    [HttpGet("{eventId:int}/images/{imageId:int}/file")]
    [ProducesResponseType<FileContentResult>(StatusCodes.Status200OK, "image/jpeg", "image/png", "image/webp")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetImageFile(int eventId, int imageId, CancellationToken cancellationToken)
    {
        var file = await eventImages.GetFileAsync(eventId, imageId, cancellationToken);
        if (file is null)
        {
            return NotFound();
        }

        Response.Headers.CacheControl = ImageCaching.PublicCacheControl;
        return File(file.Data, file.ContentType);
    }
}
