using Microsoft.AspNetCore.Mvc;
using Schuelerfirma.Api.Application.Auth;
using Schuelerfirma.Api.Application.Events;
using Schuelerfirma.Api.Application.Products;
using Schuelerfirma.Api.Contracts.Events;
using Schuelerfirma.Api.Infrastructure.Auth;

namespace Schuelerfirma.Api.Controllers;

/// <summary>
/// Events in the admin area (#14): create, change, delete. There is no list of its own, because every event is
/// public; the single event exists so the admin panel gets the ids and file names of the images.
/// </summary>
[Route("api/admin/events")]
public class AdminEventsController(EventService events) : AdminApiController
{
    // The fallback policy and [HasPermission] guarantee a logged-in user here.
    private int ActingUserId => User.GetUserId()!.Value;

    /// <summary>Returns one event with the data of its images that the admin panel needs to edit them.</summary>
    /// <response code="200">The event.</response>
    /// <response code="404">There is no such event.</response>
    [HttpGet("{id:int}")]
    [HasPermission(Permissions.EventsUpdate)]
    [ProducesResponseType<EventResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EventResponse>> Get(int id, CancellationToken cancellationToken) =>
        await events.GetEventAsync(id, cancellationToken) is { } found ? EventResponse.From(found) : NotFound();

    /// <summary>Creates an event; it is public at once.</summary>
    /// <response code="201">The new event; <c>Location</c> points to the public event (<c>/api/public/events/{id}</c>).</response>
    /// <response code="400">An input is invalid, e.g. the end is before the start.</response>
    [HttpPost]
    [HasPermission(Permissions.EventsCreate)]
    [ProducesResponseType<EventResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create(SaveEventRequest request, CancellationToken cancellationToken)
    {
        var result = await events.CreateEventAsync(ActingUserId, request.ToInput(), cancellationToken);
        if (result.Error != CatalogError.None)
        {
            return this.ToActionResult(result);
        }

        // The event is public at once, so the Location header points to the public event, not to the admin endpoint.
        var created = EventResponse.From(result.Value!);
        return CreatedAtAction(
            nameof(PublicEventsController.Get), "PublicEvents", new { id = created.EventId }, created);
    }

    /// <summary>Replaces all fields of an event; its images stay as they are.</summary>
    /// <response code="200">The changed event.</response>
    /// <response code="400">An input is invalid, e.g. the end is before the start.</response>
    /// <response code="404">There is no such event.</response>
    [HttpPut("{id:int}")]
    [HasPermission(Permissions.EventsUpdate)]
    [ProducesResponseType<EventResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(int id, SaveEventRequest request, CancellationToken cancellationToken)
    {
        var result = await events.UpdateEventAsync(ActingUserId, id, request.ToInput(), cancellationToken);
        return result.Error == CatalogError.None ? Ok(EventResponse.From(result.Value!)) : this.ToActionResult(result);
    }

    /// <summary>Deletes an event together with its images.</summary>
    /// <response code="204">Deleted.</response>
    /// <response code="404">There is no such event.</response>
    [HttpDelete("{id:int}")]
    [HasPermission(Permissions.EventsDelete)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var result = await events.DeleteEventAsync(ActingUserId, id, cancellationToken);
        return result.Error == CatalogError.None ? NoContent() : this.ToActionResult(result);
    }
}
