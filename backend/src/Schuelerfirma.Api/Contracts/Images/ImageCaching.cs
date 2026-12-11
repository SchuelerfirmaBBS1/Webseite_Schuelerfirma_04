namespace Schuelerfirma.Api.Contracts.Images;

/// <summary>How long visitors may keep image files; the same for every owner of images.</summary>
public static class ImageCaching
{
    /// <summary>
    /// <c>Cache-Control</c> of public image files: browsers and caches may keep an image for one day. An image id never
    /// gets another file, so a longer time would be possible, but then hiding the owner or deleting an image (e.g. a
    /// photo showing a person who asks for its removal) would not reach visitors who already loaded it.
    /// </summary>
    public const string PublicCacheControl = "public, max-age=86400";
}
