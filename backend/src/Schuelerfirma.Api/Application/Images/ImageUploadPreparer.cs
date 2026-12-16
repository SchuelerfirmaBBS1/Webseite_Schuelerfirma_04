using Microsoft.Extensions.Options;
using Schuelerfirma.Api.Domain;

namespace Schuelerfirma.Api.Application.Images;

/// <summary>
/// Checks and converts the files of an upload for every owner of images (products, events). Owners only check that
/// the owner exists, store the result with their repository and log; the rules for the files live here once.
/// </summary>
/// <remarks>
/// Every file goes through <see cref="IImageProcessor"/>, and only its result is returned for storing, never the
/// uploaded original. The upload is checked completely before anything is stored: if one file is rejected, the
/// result has no images, so the owner stores none.
/// </remarks>
public sealed class ImageUploadPreparer(IImageProcessor processor, IOptions<ImageUploadOptions> options)
{
    /// <summary>Name of the form field with the files; also the field of error messages about them.</summary>
    public const string FilesField = "files";

    /// <summary>Name used when the client sends no usable file name.</summary>
    public const string DefaultFileName = "bild";

    private readonly ImageUploadOptions settings = options.Value;

    /// <summary>
    /// Checks the number of files, then converts them one after the other and stops at the first rejected file.
    /// </summary>
    /// <param name="files">The uploaded files.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The images to store in the given order, or the reason why the upload is rejected.</returns>
    public async Task<ImageUploadPreparation> PrepareAsync(
        IReadOnlyList<ImageUpload> files, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(files);

        if (files.Count == 0)
        {
            return ImageUploadPreparation.Rejected("Bitte mindestens ein Bild auswählen.");
        }

        if (files.Count > settings.MaxFilesPerRequest)
        {
            return ImageUploadPreparation.Rejected(
                $"Es können höchstens {settings.MaxFilesPerRequest} Bilder auf einmal hochgeladen werden.");
        }

        var accepted = new List<NewImage>(files.Count);
        foreach (var file in files)
        {
            var fileName = CleanFileName(file.FileName);
            var result = await processor.ProcessAsync(file.Data, cancellationToken);
            if (result.Image is null)
            {
                return ImageUploadPreparation.Rejected(RejectionMessage(fileName, result.Rejection), fileName, result.Rejection);
            }

            var processed = result.Image;
            accepted.Add(new NewImage(
                new Image { FileName = fileName, ContentType = processed.ContentType, Length = processed.Data.Length },
                processed.Data));
        }

        return ImageUploadPreparation.Accepted(accepted);
    }

    /// <summary>
    /// The part after the last slash or backslash, without control characters, trimmed and shortened to
    /// <see cref="Image.FileNameMaxLength"/>; <see cref="DefaultFileName"/> if nothing is left. The result is only
    /// text for display and logs, never a path.
    /// </summary>
    public static string CleanFileName(string? fileName)
    {
        var name = fileName ?? string.Empty;
        name = name[(name.LastIndexOfAny(['/', '\\']) + 1)..];
        name = new string([.. name.Where(c => !char.IsControl(c))]).Trim();
        if (name.Length > Image.FileNameMaxLength)
        {
            name = name[..Image.FileNameMaxLength];
        }

        return name.Length == 0 ? DefaultFileName : name;
    }

    private string RejectionMessage(string fileName, ImageRejection rejection) => rejection switch
    {
        ImageRejection.UnsupportedFormat => $"„{fileName}“ ist kein unterstütztes Bild. Erlaubt sind JPEG, PNG und WebP.",
        ImageRejection.TooManyPixels =>
            $"„{fileName}“ hat zu viele Pixel (höchstens {settings.MaxSourcePixels / 1_000_000.0:0.#} Megapixel).",
        ImageRejection.TooLarge => $"„{fileName}“ ist auch nach dem Verkleinern noch zu groß.",
        _ => $"„{fileName}“ ist beschädigt oder unvollständig.",
    };
}

/// <summary>Result of <see cref="ImageUploadPreparer.PrepareAsync"/>.</summary>
/// <param name="Images">The converted images in upload order; empty if the upload is rejected.</param>
/// <param name="Message">
/// German message for the field <see cref="ImageUploadPreparer.FilesField"/> if the upload is rejected, otherwise <c>null</c>.
/// </param>
/// <param name="RejectedFileName">The cleaned name of the rejected file, if a single file was the reason (for the log).</param>
/// <param name="Rejection">Why that file was rejected, or <see cref="ImageRejection.None"/>.</param>
public sealed record ImageUploadPreparation(
    IReadOnlyList<NewImage> Images,
    string? Message,
    string? RejectedFileName,
    ImageRejection Rejection)
{
    /// <summary>Whether every file was accepted and the images can be stored.</summary>
    public bool IsAccepted => Message is null;

    /// <summary>All files were accepted.</summary>
    public static ImageUploadPreparation Accepted(IReadOnlyList<NewImage> images) => new(images, null, null, ImageRejection.None);

    /// <summary>The upload is rejected; nothing may be stored.</summary>
    public static ImageUploadPreparation Rejected(
        string message, string? fileName = null, ImageRejection rejection = ImageRejection.None) =>
        new([], message, fileName, rejection);
}
