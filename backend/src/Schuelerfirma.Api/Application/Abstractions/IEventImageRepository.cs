using Schuelerfirma.Api.Application.Images;
using Schuelerfirma.Api.Domain;

namespace Schuelerfirma.Api.Application.Abstractions;

/// <summary>
/// The images of events: creates, changes and deletes images together with their assignment (<see cref="EventImage"/>).
/// Events load their assignments with the image records through <see cref="IEventRepository"/>; the files are read
/// through <see cref="IImageRepository"/>. The counterpart of <see cref="IProductImageRepository"/>.
/// </summary>
/// <remarks>
/// <para>
/// An image is always addressed together with its event: an image id with the id of another event is treated as
/// unknown. Every event is public, so there is no visibility rule.
/// </para>
/// <para>
/// At most one image per event is the main image: whenever an assignment is saved with
/// <see cref="EventImage.IsPrimary"/> set, the other images of the event lose the flag in the same transaction.
/// Deleting an event deletes its images (<see cref="IEventRepository.DeleteAsync"/>).
/// </para>
/// </remarks>
public interface IEventImageRepository
{
    /// <summary>
    /// Saves new images with their data as images of the event, all in one transaction: either every image is stored
    /// or none. They are appended in the given order after the existing images (positions continue after the highest
    /// one), and if the event has no main image yet, the first new image becomes it.
    /// </summary>
    /// <remarks>
    /// The event stays locked until the images are stored, so two uploads to the same event get different positions,
    /// and deleting the event at the same time either waits for the upload (and deletes its images too) or makes it
    /// fail with <see cref="ReferencedEntityNotFoundException"/>.
    /// </remarks>
    /// <returns>The new assignments in the given order, each with its <see cref="EventImage.Image"/> (id set).</returns>
    /// <exception cref="ReferencedEntityNotFoundException">The event does not exist; nothing is stored.</exception>
    Task<IReadOnlyList<EventImage>> AddAsync(
        int eventId, IReadOnlyList<NewImage> images, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the assignment with <see cref="EventImage.Image"/> loaded, or <c>null</c> if the event has no such image.
    /// </summary>
    Task<EventImage?> GetAsync(int eventId, int imageId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves <see cref="EventImage.SortOrder"/>, <see cref="EventImage.IsPrimary"/> and the
    /// <see cref="Image.Description"/> of <see cref="EventImage.Image"/> for the image identified by
    /// <see cref="EventImage.EventId"/> and <see cref="EventImage.ImageId"/>. Runs one after the other with uploads
    /// to the same event, so the event keeps at most one main image.
    /// </summary>
    /// <returns><c>false</c> if the event has no such image.</returns>
    Task<bool> UpdateAsync(EventImage assignment, CancellationToken cancellationToken = default);

    /// <summary>Deletes the image with its data and its assignment.</summary>
    /// <returns><c>false</c> if the event has no such image.</returns>
    Task<bool> DeleteAsync(int eventId, int imageId, CancellationToken cancellationToken = default);

    /// <summary>Whether the event has this image.</summary>
    Task<bool> ContainsAsync(int eventId, int imageId, CancellationToken cancellationToken = default);
}
