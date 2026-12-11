using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Schuelerfirma.Api.Application.Events;
using Schuelerfirma.Api.Domain;

namespace Schuelerfirma.Api.Contracts.Events;

/// <summary>
/// Body of <c>POST /api/admin/events</c> and <c>PUT /api/admin/events/{id}</c>; <c>PUT</c> replaces all fields.
/// Dates as <c>"2026-12-05"</c>, times as <c>"18:00"</c>, both local in Berlin. Texts are plain text, never HTML.
/// </summary>
/// <param name="Name">Name, at most 200 characters.</param>
/// <param name="Description">Optional description, at most 4000 characters; <c>null</c> removes it.</param>
/// <param name="Location">Where it takes place, at most 200 characters.</param>
/// <param name="StartDate">Day the event starts.</param>
/// <param name="StartTime">Time it starts; leave out for an all-day event.</param>
/// <param name="EndDate">Last day; leave out if it ends on the start day. Not before the start day.</param>
/// <param name="EndTime">Time it ends; only together with a start time, not before the start.</param>
public sealed record SaveEventRequest(
    [Required(ErrorMessage = "Bitte einen Namen angeben."), StringLength(Event.NameMaxLength, ErrorMessage = "Der Name darf höchstens {1} Zeichen lang sein.")] string Name,
    [StringLength(Event.DescriptionMaxLength, ErrorMessage = "Die Beschreibung darf höchstens {1} Zeichen lang sein.")] string? Description,
    [Required(ErrorMessage = "Bitte einen Ort angeben."), StringLength(Event.LocationMaxLength, ErrorMessage = "Der Ort darf höchstens {1} Zeichen lang sein.")] string Location,
    [Required(ErrorMessage = "Bitte ein Startdatum angeben.")] DateOnly? StartDate,
    [property: JsonConverter(typeof(HourMinuteJsonConverter))] TimeOnly? StartTime,
    DateOnly? EndDate,
    [property: JsonConverter(typeof(HourMinuteJsonConverter))] TimeOnly? EndTime)
{
    /// <summary>The fields for <see cref="EventService"/>.</summary>
    public EventInput ToInput() => new(Name, Description, Location, StartDate!.Value, StartTime, EndDate, EndTime);
}
