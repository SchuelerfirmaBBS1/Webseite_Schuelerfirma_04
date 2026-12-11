using Schuelerfirma.Api.Application.Abstractions;
using Schuelerfirma.Api.Application.Auth;
using Schuelerfirma.Api.Application.Images;
using Schuelerfirma.Api.Application.Products;
using Schuelerfirma.Api.Domain;

namespace Schuelerfirma.Api.Application.Events;

/// <summary>
/// Images of events: upload, edit and delete in the admin area, deliver to visitors. The counterpart of
/// <see cref="ProductImageService"/>, with the same rules from <see cref="ImageUploadPreparer"/> and
/// <see cref="ImageRules"/>.
/// </summary>
/// <remarks>
/// An upload with several files is checked completely first and then stored in one transaction: if one file is
/// rejected or storing fails, none is stored. Every event is public, so every image of an existing event is delivered.
/// </remarks>
public sealed class EventImageService(
    IEventRepository events,
    IEventImageRepository eventImages,
    IImageRepository images,
    ImageUploadPreparer preparer,
    ILogger<EventImageService> logger)
{
    /// <summary>
    /// Checks, converts and stores <paramref name="files"/> as new images of the event, appended after the existing
    /// ones. If the event has no main image yet, the first new image becomes it.
    /// </summary>
    /// <param name="actingUserId">The user who does this (for the log).</param>
    /// <param name="eventId">The event.</param>
    /// <param name="files">The uploaded files.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>
    /// The new images; invalid at <see cref="ImageUploadPreparer.FilesField"/> if a file is rejected, not found for an
    /// unknown event.
    /// </returns>
    public async Task<CatalogResult<IReadOnlyList<EventImage>>> UploadAsync(
        int actingUserId, int eventId, IReadOnlyList<ImageUpload> files, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(files);

        // Checked before the files are processed; the repository checks again while storing.
        if (await events.GetByIdAsync(eventId, cancellationToken) is null)
        {
            return CatalogResult<IReadOnlyList<EventImage>>.NotFound;
        }

        var prepared = await preparer.PrepareAsync(files, cancellationToken);
        if (!prepared.IsAccepted)
        {
            if (prepared.RejectedFileName is not null)
            {
                logger.LogInformation(
                    "User {ActorId} uploaded a rejected image {FileName} for event {EventId}: {Rejection}",
                    actingUserId, LogText.Safe(prepared.RejectedFileName), eventId, prepared.Rejection);
            }

            return CatalogResult<IReadOnlyList<EventImage>>.Invalid(ImageUploadPreparer.FilesField, prepared.Message!);
        }

        IReadOnlyList<EventImage> saved;
        try
        {
            // One transaction for all files: either the whole upload is stored or nothing.
            saved = await eventImages.AddAsync(eventId, prepared.Images, cancellationToken);
        }
        catch (ReferencedEntityNotFoundException)
        {
            // The event was deleted in the meantime.
            return CatalogResult<IReadOnlyList<EventImage>>.NotFound;
        }

        foreach (var assignment in saved)
        {
            logger.LogInformation(
                "User {ActorId} uploaded image {ImageId} ({FileName}, {Length} bytes) to event {EventId}",
                actingUserId, assignment.ImageId, LogText.Safe(assignment.Image?.FileName), assignment.Image?.Length, eventId);
        }

        return CatalogResult<IReadOnlyList<EventImage>>.Success(saved);
    }

    /// <summary>Changes description, position and main-image flag of an image of the event.</summary>
    /// <returns>The changed image; invalid with the field name, or not found.</returns>
    public async Task<CatalogResult<EventImage>> UpdateAsync(
        int actingUserId, int eventId, int imageId, ImageInput input, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);

        var check = ImageRules.Check(input);
        if (!check.IsValid)
        {
            return CatalogResult<EventImage>.Invalid(check.Field!, check.Message!);
        }

        var assignment = new EventImage
        {
            EventId = eventId,
            ImageId = imageId,
            Image = new Image { ImageId = imageId, Description = check.Description },
            SortOrder = input.SortOrder,
            IsPrimary = input.IsPrimary,
        };
        if (!await eventImages.UpdateAsync(assignment, cancellationToken))
        {
            return CatalogResult<EventImage>.NotFound;
        }

        logger.LogInformation(
            "User {ActorId} changed image {ImageId} of event {EventId} (position {SortOrder}, main image {IsPrimary})",
            actingUserId, imageId, eventId, input.SortOrder, input.IsPrimary);
        var saved = await eventImages.GetAsync(eventId, imageId, cancellationToken);
        return saved is null ? CatalogResult<EventImage>.NotFound : CatalogResult<EventImage>.Success(saved);
    }

    /// <summary>Deletes an image with its data. If it was the main image, the event has none until one is chosen.</summary>
    /// <returns>The deleted image as it was, or not found.</returns>
    public async Task<CatalogResult<EventImage>> DeleteAsync(
        int actingUserId, int eventId, int imageId, CancellationToken cancellationToken = default)
    {
        var assignment = await eventImages.GetAsync(eventId, imageId, cancellationToken);
        if (assignment is null || !await eventImages.DeleteAsync(eventId, imageId, cancellationToken))
        {
            return CatalogResult<EventImage>.NotFound;
        }

        logger.LogInformation(
            "User {ActorId} deleted image {ImageId} ({FileName}) of event {EventId}",
            actingUserId, imageId, LogText.Safe(assignment.Image?.FileName), eventId);
        return CatalogResult<EventImage>.Success(assignment);
    }

    /// <summary>The image file; <c>null</c> if the event has no such image.</summary>
    public async Task<ImageFile?> GetFileAsync(int eventId, int imageId, CancellationToken cancellationToken = default) =>
        await eventImages.ContainsAsync(eventId, imageId, cancellationToken)
            ? await images.GetFileAsync(imageId, cancellationToken)
            : null;
}
