using System.Text.Json.Serialization;
using Schuelerfirma.Api.Contracts.Images;
using Schuelerfirma.Api.Domain;

namespace Schuelerfirma.Api.Contracts.Events;

/// <summary>An event as the admin area sees it: with the image ids and file names it needs to edit the images.</summary>
/// <param name="EventId">Id of the event.</param>
/// <param name="Name">Name.</param>
/// <param name="Description">Description, or <c>null</c>.</param>
/// <param name="Location">Location.</param>
/// <param name="StartDate">Day the event starts (<c>"2026-12-05"</c>, Berlin).</param>
/// <param name="StartTime">Time it starts (<c>"18:00"</c>, Berlin), or <c>null</c> for an all-day event.</param>
/// <param name="EndDate">Last day, or <c>null</c> if it ends on the start day.</param>
/// <param name="EndTime">Time it ends, or <c>null</c>.</param>
/// <param name="Images">The images, ordered by <c>SortOrder</c>; their <c>url</c> is the public file, because every event is public.</param>
public sealed record EventResponse(
    int EventId,
    string Name,
    string? Description,
    string Location,
    DateOnly StartDate,
    [property: JsonConverter(typeof(HourMinuteJsonConverter))] TimeOnly? StartTime,
    DateOnly? EndDate,
    [property: JsonConverter(typeof(HourMinuteJsonConverter))] TimeOnly? EndTime,
    IReadOnlyList<ImageResponse> Images)
{
    /// <summary>Maps an event loaded by the repository.</summary>
    public static EventResponse From(Event @event)
    {
        ArgumentNullException.ThrowIfNull(@event);
        return new(
            @event.EventId,
            @event.Name,
            @event.Description,
            @event.Location,
            @event.StartDate,
            @event.StartTime,
            @event.EndDate,
            @event.EndTime,
            [.. @event.Images.Select(EventImageResponses.ForAdmin)]);
    }
}

/// <summary>
/// An event as visitors see it. Own class for the public area, so an internal field added to the admin response later
/// cannot become public by accident; the images have no file names or sizes.
/// </summary>
/// <param name="Id">Id of the event.</param>
/// <param name="Name">Name (plain text).</param>
/// <param name="Description">Description (plain text), or <c>null</c>.</param>
/// <param name="Location">Location (plain text).</param>
/// <param name="StartDate">Day the event starts (<c>"2026-12-05"</c>, Berlin).</param>
/// <param name="StartTime">Time it starts (<c>"18:00"</c>, Berlin), or <c>null</c> for an all-day event.</param>
/// <param name="EndDate">Last day, or <c>null</c> if it ends on the start day.</param>
/// <param name="EndTime">Time it ends, or <c>null</c>.</param>
/// <param name="Images">The images, ordered by <c>SortOrder</c>.</param>
public sealed record PublicEventResponse(
    int Id,
    string Name,
    string? Description,
    string Location,
    DateOnly StartDate,
    [property: JsonConverter(typeof(HourMinuteJsonConverter))] TimeOnly? StartTime,
    DateOnly? EndDate,
    [property: JsonConverter(typeof(HourMinuteJsonConverter))] TimeOnly? EndTime,
    IReadOnlyList<PublicImageResponse> Images)
{
    /// <summary>Maps an event loaded by the repository.</summary>
    public static PublicEventResponse From(Event @event)
    {
        ArgumentNullException.ThrowIfNull(@event);
        return new(
            @event.EventId,
            @event.Name,
            @event.Description,
            @event.Location,
            @event.StartDate,
            @event.StartTime,
            @event.EndDate,
            @event.EndTime,
            [.. @event.Images.Select(EventImageResponses.ForPublic)]);
    }
}

/// <summary>Maps the images of an event (<see cref="EventImage"/> with its image loaded) to the responses.</summary>
public static class EventImageResponses
{
    /// <summary>URL of the file; the same for visitors and the admin area, because every event is public.</summary>
    public static string PublicUrl(int eventId, int imageId) => $"/api/public/events/{eventId}/images/{imageId}/file";

    /// <summary>The image as the admin area sees it.</summary>
    public static ImageResponse ForAdmin(EventImage assignment)
    {
        ArgumentNullException.ThrowIfNull(assignment);
        return ImageResponse.Create(
            LoadedImage(assignment), assignment.SortOrder, assignment.IsPrimary, PublicUrl(assignment.EventId, assignment.ImageId));
    }

    /// <summary>The image as visitors see it.</summary>
    public static PublicImageResponse ForPublic(EventImage assignment)
    {
        ArgumentNullException.ThrowIfNull(assignment);
        return PublicImageResponse.Create(
            LoadedImage(assignment), assignment.IsPrimary, PublicUrl(assignment.EventId, assignment.ImageId));
    }

    private static Image LoadedImage(EventImage assignment) =>
        assignment.Image ?? throw new InvalidOperationException($"Image {assignment.ImageId} of the event is not loaded.");
}
