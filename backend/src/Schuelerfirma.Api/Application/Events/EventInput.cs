namespace Schuelerfirma.Api.Application.Events;

/// <summary>The editable fields of an event, as the admin area sends them. Dates and times are local in Berlin.</summary>
/// <param name="Name">Name; leading and trailing spaces are removed.</param>
/// <param name="Description">Optional description; an empty text is stored as <c>null</c>.</param>
/// <param name="Location">Where it takes place; leading and trailing spaces are removed.</param>
/// <param name="StartDate">Day the event starts.</param>
/// <param name="StartTime">Time it starts (hours and minutes), or <c>null</c> for an all-day event.</param>
/// <param name="EndDate">Last day, or <c>null</c> if it ends on the start day.</param>
/// <param name="EndTime">Time it ends (hours and minutes), only together with a start time.</param>
public sealed record EventInput(
    string Name,
    string? Description,
    string Location,
    DateOnly StartDate,
    TimeOnly? StartTime,
    DateOnly? EndDate,
    TimeOnly? EndTime);
