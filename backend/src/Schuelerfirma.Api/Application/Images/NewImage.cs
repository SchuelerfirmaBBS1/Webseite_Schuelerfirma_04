using Schuelerfirma.Api.Domain;

namespace Schuelerfirma.Api.Application.Images;

/// <summary>An image to store: its record and the processed file (never the uploaded original).</summary>
/// <param name="Image">File name, description, media type and length; the id is set when it is stored.</param>
/// <param name="Data">The processed image file.</param>
public sealed record NewImage(Image Image, byte[] Data);
