namespace Schuelerfirma.Api.Domain;

/// <summary>
/// Assigns an <see cref="Image"/> to an <see cref="Event"/>, with its position and whether it is the main image.
/// An image belongs to at most one event (<see cref="ImageId"/> is the key); the counterpart of
/// <see cref="ProductImage"/>.
/// </summary>
public class EventImage
{
    /// <summary>The image; primary key, so an image cannot be assigned to two events.</summary>
    public int ImageId { get; set; }

    /// <summary>The image record (without data); loaded by the repositories.</summary>
    public Image? Image { get; set; }

    /// <summary>The event.</summary>
    public int EventId { get; set; }

    /// <summary>The event.</summary>
    public Event? Event { get; set; }

    /// <summary>Position in the list of images of the event; lower values come first.</summary>
    public int SortOrder { get; set; }

    /// <summary>Whether this is the main image of the event (at most one per event).</summary>
    public bool IsPrimary { get; set; }
}
